'--------------------------------------------------------------------------------------------------
' SysPurge: CleanerList.vb - shared logic for the cleaner ListViews (frmFS, frmReg, frmMSApps, frmApps)
'    © 2026 Remus Rigo
'       v1.0.20261120
'
'    One ListView row = one CleanAction. The same action data is used to calculate the Size
'    column (in background) and to do the clean, so both always work on the same paths/keys.
'--------------------------------------------------------------------------------------------------

Imports System.Diagnostics.Eventing.Reader
Imports System.IO
Imports System.Threading
Imports Microsoft.Win32

'--------------------------------------------------------------------------------------------------
' RegTarget: a registry key whose values are deleted (one TaskCleanRegValues call)
Friend Class RegTarget
   Public ReadOnly Root As RegistryKey
   Public ReadOnly KeyPath As String
   Public ReadOnly IncludeDefault As Boolean

   Public Sub New(root As RegistryKey, keyPath As String, Optional includeDefault As Boolean = False)
      Me.Root = root
      Me.KeyPath = keyPath
      Me.IncludeDefault = includeDefault
   End Sub
End Class

'--------------------------------------------------------------------------------------------------
' CleanAction: what one ListView row cleans
Friend Class CleanAction
   Public Name As String
   Public Group As String
   Public DefaultChecked As Boolean                         ' isChecked value the row was added with
   Public Targets As New List(Of CleanTarget)               ' folders/files
   Public Reg As RegTarget                                  ' registry values
   Public CustomClean As Action(Of ListView, ListViewItem)  ' anything else (e.g. TaskClearEventLogs)
   Public CustomSize As Func(Of CancellationToken, String)  ' Size column text for CustomClean
   Public BeforeClean As Action                             ' optional: stop services, take ownership, ...
   Public AfterClean As Action                              ' optional: restart services (always runs)
End Class

'--------------------------------------------------------------------------------------------------
' CleanerList: drives one ListView (columns, items, background size scan, run, progress drawing)
Friend Class CleanerList

   Private Const COL_SIZE As Integer = 1
   Private Const COL_PROGRESS As Integer = 3

   Private ReadOnly lv As ListView
   Private ReadOnly log As Logger
   Private ReadOnly actions As New Dictionary(Of ListViewItem, CleanAction)
   Private grp As ListViewGroup
   Private sizeCts As CancellationTokenSource

   ' Running clean: stop signal + the background work (both Nothing when idle)
   Private runCts As CancellationTokenSource
   Private runTask As Task

   ' Every list with a clean in progress (UI thread only), so the main form can stop them on exit
   Private Shared ReadOnly running As New HashSet(Of CleanerList)

   Public ReadOnly Property IsRunning As Boolean
      Get
         Return runTask IsNot Nothing
      End Get
   End Property

   ''' <summary>True while any page is cleaning.</summary>
   Public Shared ReadOnly Property AnyRunning As Boolean
      Get
         Return running.Count > 0
      End Get
   End Property

   ''' <summary>
   ''' Asks every running clean to stop at the next safe point (between files / rows).
   ''' The row being cleaned still runs its AfterClean (e.g. restarts Windows Update services).
   ''' </summary>
   Public Shared Sub StopAll()
      For Each c In running
         c.runCts?.Cancel()
      Next
   End Sub

   ''' <summary>Completes when every running clean has finished or stopped.</summary>
   Public Shared Function WhenAllStopped() As Task
      Return Task.WhenAll(running.Select(Function(c) c.runTask).Where(Function(t) t IsNot Nothing).ToArray())
   End Function

   '-----------------------------------------------------------------------------------------------
   ' Configures the ListView: call once from the form's Load
   Public Sub New(listView As ListView, logger As Logger)
      lv = listView
      log = logger

      lv.View = View.Details
      lv.FullRowSelect = False
      lv.CheckBoxes = True
      lv.OwnerDraw = True

      ' Fill the space above the bottom action bar (pnlBottom).
      ' BringToFront = docked last, so the bar takes its space first.
      lv.Dock = DockStyle.Fill
      lv.BringToFront()

      lv.Columns.Clear()
      lv.Columns.Add("Action", 60)
      lv.Columns.Add("Size", 60)
      lv.Columns.Add("Deleted", 60)
      lv.Columns.Add("Progress", 60)

      AddHandler lv.Resize, Sub() ResizeListViewColumns(lv)
      AddHandler lv.DrawColumnHeader, Sub(s, e) e.DrawDefault = True
      AddHandler lv.DrawItem, Sub(s, e) Return         ' rows are drawn per sub-item
      AddHandler lv.DrawSubItem, AddressOf DrawSubItem

      AttachContextMenu()
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' Right-click menu: Check all / Uncheck all / Defaults
   Private Sub AttachContextMenu()
      Dim menu As New ContextMenuStrip()
      Dim miCheck = menu.Items.Add("Check all", Nothing, Sub() CheckAll(True))
      Dim miUncheck = menu.Items.Add("Uncheck all", Nothing, Sub() CheckAll(False))
      menu.Items.Add(New ToolStripSeparator())
      Dim miDefaults = menu.Items.Add("Defaults", Nothing, Sub() CheckDefaults())

      ' Enable only what makes sense for the current state
      AddHandler menu.Opening,
         Sub(s, e)
            Dim all = lv.Items.Cast(Of ListViewItem)()
            miCheck.Enabled = all.Any(Function(i) Not i.Checked)
            miUncheck.Enabled = all.Any(Function(i) i.Checked)
            miDefaults.Enabled = all.Any(Function(i) i.Checked <> IsDefaultChecked(i))
         End Sub

      lv.ContextMenuStrip = menu
   End Sub

   Public Sub CheckAll(checked As Boolean)
      SetChecked(Function(i) checked)
   End Sub

   ' Restores each row to the isChecked value it was added with (AddItem/AddRegItem/AddCustomItem)
   Public Sub CheckDefaults()
      SetChecked(AddressOf IsDefaultChecked)
   End Sub

   Private Function IsDefaultChecked(item As ListViewItem) As Boolean
      Dim act As CleanAction = Nothing
      Return actions.TryGetValue(item, act) AndAlso act.DefaultChecked
   End Function

   Private Sub SetChecked(getValue As Func(Of ListViewItem, Boolean))
      lv.BeginUpdate()
      Try
         For Each item As ListViewItem In lv.Items
            item.Checked = getValue(item)
         Next
      Finally
         lv.EndUpdate()
      End Try
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' Build: clears the list, lets the form add groups/items, then starts the size scan
   Public Sub Build(addItems As Action)
      CancelSizeScan()
      actions.Clear()
      grp = Nothing

      lv.BeginUpdate()
      Try
         lv.Items.Clear()
         lv.Groups.Clear()
         addItems()
         ResizeListViewColumns(lv, True)
      Finally
         lv.EndUpdate()
      End Try

      StartSizeScan()
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' Add ListView Group
   Public Sub AddGroup(name As String)
      grp = New ListViewGroup(name)
      lv.Groups.Add(grp)
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' Add a row that cleans folders/files
   Public Function AddItem(name As String, isChecked As Boolean, ParamArray targets() As CleanTarget) As CleanAction
      Dim act = NewRow(name, isChecked)

      ' skip empty paths and duplicates (same folder + mask), so sizes aren't counted twice
      Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
      For Each t As CleanTarget In targets
         If String.IsNullOrEmpty(t.Path) Then Continue For
         If seen.Add(t.Path.TrimEnd("\"c) & "|" & t.Mask) Then act.Targets.Add(t)
      Next

      Return act
   End Function

   '-----------------------------------------------------------------------------------------------
   ' Add a row that deletes the values of a registry key
   Public Function AddRegItem(name As String, isChecked As Boolean, root As RegistryKey, keyPath As String,
                              Optional includeDefault As Boolean = False) As CleanAction
      Dim act = NewRow(name, isChecked)
      act.Reg = New RegTarget(root, keyPath, includeDefault)
      Return act
   End Function

   '-----------------------------------------------------------------------------------------------
   ' Add a row with its own clean (and optional size) logic
   Public Function AddCustomItem(name As String, isChecked As Boolean, clean As Action(Of ListView, ListViewItem),
                                 Optional size As Func(Of CancellationToken, String) = Nothing) As CleanAction
      Dim act = NewRow(name, isChecked)
      act.CustomClean = clean
      act.CustomSize = size
      Return act
   End Function

   Private Function NewRow(name As String, isChecked As Boolean) As CleanAction
      Dim item As New ListViewItem(name)
      item.SubItems.Add("...")          ' Size (calculated in background)
      item.SubItems.Add("")             ' Deleted
      item.SubItems.Add("")             ' Progress
      item.Checked = isChecked
      item.Tag = 0
      item.Group = grp
      lv.Items.Add(item)

      Dim act As New CleanAction With {.Name = name, .Group = If(grp Is Nothing, "", grp.Header),
                                       .DefaultChecked = isChecked}
      actions(item) = act
      Return act
   End Function

   '-----------------------------------------------------------------------------------------------
   ' Run: cleans the checked rows on a background thread, then refreshes the Size column
   Public Async Function RunAsync() As Task
      If IsRunning Then Return

      ' Gather the items on the UI thread (in ListView order)
      Dim work As New List(Of KeyValuePair(Of ListViewItem, CleanAction))()
      For Each item As ListViewItem In lv.Items
         Dim act As CleanAction = Nothing
         If item.Checked AndAlso actions.TryGetValue(item, act) Then
            work.Add(New KeyValuePair(Of ListViewItem, CleanAction)(item, act))
         End If
      Next

      ' Stop the size scan so it doesn't compete with the delete for the disk
      CancelSizeScan()

      runCts = New CancellationTokenSource()
      Dim token As CancellationToken = runCts.Token
      runTask = Task.Run(Sub() ProcessActions(work, token))
      running.Add(Me)
      Try
         Await runTask
      Catch ex As Exception
         log.Msg.Error($"Cleanup failed: {ex.Message}")
      Finally
         running.Remove(Me)
         runTask = Nothing
         runCts.Dispose()
         runCts = Nothing
      End Try

      ' The run has completed (or was stopped): now update the freed space card
      SpaceStats.NotifyChanged()

      ' Refresh the Size column with what is left
      StartSizeScan()
   End Function

   Private Sub ProcessActions(work As List(Of KeyValuePair(Of ListViewItem, CleanAction)), token As CancellationToken)
      For Each kv In work
         Dim item As ListViewItem = kv.Key
         Dim act As CleanAction = kv.Value

         ' Stop requested: don't start another row
         If token.IsCancellationRequested Then
            log.Msg.Info("Clean stopped by the user")
            Return
         End If

         log.Msg.Info($"Clean: {act.Group}: {act.Name}")
         Try
            act.BeforeClean?.Invoke()

            If act.CustomClean IsNot Nothing Then
               act.CustomClean(lv, item)
            ElseIf act.Reg IsNot Nothing Then
               TaskCleanRegValues(lv, item, act.Reg.Root, act.Reg.KeyPath, act.Reg.IncludeDefault)
            Else
               TaskCleanTargets(lv, item, act.Targets, token)
            End If
         Catch ex As Exception
            log.Msg.Warning($"{act.Name}: {ex.Message}")
            SetTaskProgressBytes(lv, item, 0, 100)
         Finally
            ' runs even if the clean failed (e.g. restart Windows Update services)
            Try
               act.AfterClean?.Invoke()
            Catch ex As Exception
               log.Msg.Warning($"{act.Name}: {ex.Message}")
            End Try
         End Try
      Next
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' Size scan: calculates the Size column of every row in background (sequential: parallel scans
   ' of the same disk are slower). Cancelled by Build, RunAsync and the form's FormClosing.
   Public Sub CancelSizeScan()
      sizeCts?.Cancel()
   End Sub

   Private Sub StartSizeScan()
      CancelSizeScan()
      sizeCts = New CancellationTokenSource()
      Dim token As CancellationToken = sizeCts.Token
      Dim work = actions.ToList()       ' snapshot taken on the UI thread

      Task.Run(Sub()
                  For Each kv In work
                     If token.IsCancellationRequested Then Return

                     Dim text As String
                     Try
                        text = GetSizeText(kv.Value, token)
                     Catch ex As Exception
                        text = "?"
                     End Try
                     If token.IsCancellationRequested Then Return

                     Try
                        If Not lv.IsHandleCreated Then Return
                        lv.BeginInvoke(Sub()
                                          If token.IsCancellationRequested OrElse kv.Key.ListView Is Nothing Then Return
                                          kv.Key.SubItems(COL_SIZE).Text = text
                                          ResizeListViewColumns(lv, True)
                                       End Sub)
                     Catch ex As ObjectDisposedException
                        Return
                     Catch ex As InvalidOperationException
                        Return
                     End Try
                  Next
               End Sub, token)
   End Sub

   Private Shared Function GetSizeText(act As CleanAction, token As CancellationToken) As String
      If act.CustomClean IsNot Nothing Then
         Return If(act.CustomSize Is Nothing, "", act.CustomSize(token))
      End If

      If act.Reg IsNot Nothing Then
         Return $"{CountRegValues(act.Reg)} entries"
      End If

      If act.Targets.Count = 0 Then Return ""

      Dim total As Long = 0
      For Each t As CleanTarget In act.Targets
         total += GetTargetSize(t, token)
      Next
      Return FormatBytes(total)
   End Function

   Private Shared Function CountRegValues(r As RegTarget) As Integer
      If r.Root Is Nothing Then Return 0
      Using key As RegistryKey = r.Root.OpenSubKey(r.KeyPath, False)
         If key Is Nothing Then Return 0
         Return key.GetValueNames().Count(Function(n) r.IncludeDefault OrElse n <> "")
      End Using
   End Function

   '-----------------------------------------------------------------------------------------------
   ' Size helper for the "EventViewer: Logs" row: total size of all event log files
   Public Shared Function GetEventLogsSize(token As CancellationToken) As String
      Dim total As Long = 0
      Using session As New EventLogSession()
         For Each name As String In session.GetLogNames()
            If token.IsCancellationRequested Then Exit For
            Try
               total += If(session.GetLogInformation(name, PathType.LogName).FileSize, 0L)
            Catch
               ' log not readable: skip
            End Try
         Next
      End Using
      Return FormatBytes(total)
   End Function

   '-----------------------------------------------------------------------------------------------
   ' DrawSubItem: default drawing, except the Progress column (progress bar, value in item.Tag)
   Private Sub DrawSubItem(sender As Object, e As DrawListViewSubItemEventArgs)
      If e.ColumnIndex <> COL_PROGRESS Then
         e.DrawDefault = True
         Return
      End If

      e.DrawBackground()

      Const COLOR_FILL_ACTIVE As Integer = &HD07800
      Const COLOR_FILL_DONE As Integer = &H50B000
      Const COLOR_BORDER As Integer = &HAAAAAA
      Const PADDING_H As Integer = 3
      Const PADDING_V As Integer = 4

      Dim rect As Rectangle = e.Bounds
      rect.Inflate(-PADDING_H, -PADDING_V)

      Dim progress As Integer = If(TypeOf e.Item.Tag Is Integer, CInt(e.Item.Tag), 0)
      Dim g = e.Graphics

      Using bg As New SolidBrush(lv.BackColor)         ' follows the list's colours (dark UI)
         g.FillRectangle(bg, rect)
      End Using

      If progress > 0 Then
         Dim fillWidth = CInt(rect.Width * progress / 100.0)
         Dim fillRect = New Rectangle(rect.Left, rect.Top, fillWidth, rect.Height)
         Dim fillColor = If(progress >= 100, ColorTranslator.FromWin32(COLOR_FILL_DONE),
                                            ColorTranslator.FromWin32(COLOR_FILL_ACTIVE))
         Using br As New SolidBrush(fillColor)
            g.FillRectangle(br, fillRect)
         End Using
      End If

      Using pen As New Pen(If(lv.BackColor.GetBrightness() < 0.5F, Color.FromArgb(64, 64, 64), ColorTranslator.FromWin32(COLOR_BORDER)))
         g.DrawRectangle(pen, rect)
      End Using

      If progress > 0 Then
         ' smaller text; white on a dark list (readable on the blue and the green fill)
         If progressFont Is Nothing OrElse progressFont.FontFamily.Name <> lv.Font.FontFamily.Name Then
            progressFont?.Dispose()
            progressFont = New Font(lv.Font.FontFamily, Math.Max(6.5F, lv.Font.Size - 1.5F))
         End If
         Dim textColor = If(lv.BackColor.GetBrightness() < 0.5F, Color.White, Color.Black)
         TextRenderer.DrawText(g, progress.ToString() & "%", progressFont, rect, textColor,
                               TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding)
      End If
   End Sub

   Private progressFont As Font

End Class
