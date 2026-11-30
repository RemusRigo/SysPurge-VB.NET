'--------------------------------------------------------------------------------------------------
' SysPurge: Cleaner for Windows
'    © 2026 Remus Rigo
'       v1.2.20261129
'
'    Dark UI: sidebar navigation + rounded main panel. The cleaner pages (frmFS, frmReg,
'    frmMSApps, frmApps) are unchanged; they are restyled at runtime by DarkSkin.
'--------------------------------------------------------------------------------------------------

Public Class frmSysPurge

   Private Class PageInfo
      Public Key As String
      Public Title As String
      Public Subtitle As String
      Public Icon As Image
      Public GetForm As Func(Of Form)
   End Class

   Private ReadOnly pages As New List(Of PageInfo)
   Private ReadOnly skinned As New HashSet(Of Form)
   Private currentPage As Form

   '-----------------------------------------------------------------------------------------------
   ' Shows a page form in the main panel (created/styled on first use, then kept)
   Public Sub ProcessOptions(frm As Form)
      If frm Is Nothing OrElse frm Is currentPage Then Return

      If frm.Parent IsNot host Then
         frm.TopLevel = False
         frm.FormBorderStyle = FormBorderStyle.None
         frm.Dock = DockStyle.Fill
         host.Controls.Add(frm)
      End If

      ' First visit: the page loads and is restyled while the host can't draw, so it appears
      ' in one go (already dark) instead of flashing the old light look first.
      Dim firstVisit = skinned.Add(frm)
      If firstVisit Then DarkUI.SuspendDrawing(host)
      Try
         host.SuspendLayout()
         frm.Show()
         frm.BringToFront()
         If firstVisit Then DarkSkin.ApplyToPage(frm)    ' after Show, so the page's Load has run
         currentPage?.Hide()
         currentPage = frm
         host.ResumeLayout()
      Finally
         If firstVisit Then DarkUI.ResumeDrawing(host)
      End Try

      Dim info = pages.FirstOrDefault(Function(p) p.GetForm() Is frm)
      If info IsNot Nothing Then
         nav.SelectedKey = info.Key
         lblTitle.Text = info.Title
         lblSubtitle.Text = info.Subtitle
         headerIcon.Icon = info.Icon
         headerIcon.Invalidate()
      End If
   End Sub

   Private Sub AddPage(key As String, title As String, subtitle As String, icon As Image, getForm As Func(Of Form))
      pages.Add(New PageInfo With {.Key = key, .Title = title, .Subtitle = subtitle, .Icon = icon, .GetForm = getForm})
      nav.Add(New SideNav.Item With {.Key = key, .Text = title, .Icon = icon})
   End Sub

   Private Sub frmSysPurge_Load(sender As Object, e As EventArgs) Handles MyBase.Load
      Me.Text = appTitle
      Me.BackColor = DarkUI.Sidebar
      For Each c As Control In New Control() {sidebar, pnlBrand, pnlStatus, pnlMainHost}
         c.BackColor = DarkUI.Sidebar
      Next
      For Each c As Control In New Control() {mainPanel, pnlHeader, host}
         c.BackColor = DarkUI.Main
      Next
      lblTitle.Font = DarkUI.Title
      lblTitle.ForeColor = DarkUI.Text
      lblSubtitle.Font = DarkUI.Small
      lblSubtitle.ForeColor = DarkUI.TextMuted

      AddPage("fs", "File System", "Temporary files, logs, caches and the Recycle Bin", My.Resources.Explorer, Function() frmFS)
      AddPage("reg", "Registry", "Windows and DirectX registry leftovers", My.Resources.Registry, Function() frmReg)
      AddPage("msapps", "MS Apps", "Caches and logs of Microsoft apps and components", My.Resources.Windows, Function() frmMSApps)
      AddPage("apps", "Apps", "Caches of other installed apps", My.Resources.Apps, Function() frmApps)
      nav.Add(New SideNav.Item With {.IsSeparator = True})
      nav.Add(New SideNav.Item With {.Key = "about", .Text = "About", .Glyph = ChrW(&HE946)})

      AddFreedSpaceCard()

      ProcessOptions(frmFS)
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' Freed space card: sidebar, just above the elevation status; updated when a clean run completes
   Private freedCard As GlassCard

   Private Sub AddFreedSpaceCard()
      freedCard = New GlassCard With {.Dock = DockStyle.Bottom, .Glyph = ChrW(&HEDA2), .Caption = "Space freed"}
      freedCard.Height = freedCard.PreferredCardHeight()
      sidebar.Controls.Add(freedCard)
      ' Docking runs from the last control to the first: nav (Fill) must stay first, the card goes
      ' right after it, so pnlStatus is docked to the bottom before the card (the card sits above it)
      sidebar.Controls.SetChildIndex(freedCard, sidebar.Controls.GetChildIndex(nav) + 1)
      UpdateFreedSpaceCard()
      AddHandler SpaceStats.Changed, AddressOf SpaceStats_Changed
   End Sub

   Private Sub UpdateFreedSpaceCard()
      freedCard.Value = FormatBytes(SpaceStats.SessionBytes)
   End Sub

   ' Raised when a clean run has completed (queued, so it also works if raised from another thread)
   Private Sub SpaceStats_Changed()
      If IsDisposed OrElse Not IsHandleCreated Then Return
      Try
         BeginInvoke(New Action(AddressOf UpdateFreedSpaceCard))
      Catch ex As InvalidOperationException
         ' the window is closing
      End Try
   End Sub

   Private Sub frmSysPurge_FormClosed(sender As Object, e As FormClosedEventArgs) Handles Me.FormClosed
      RemoveHandler SpaceStats.Changed, AddressOf SpaceStats_Changed
   End Sub

   Protected Overrides Sub OnHandleCreated(e As EventArgs)
      MyBase.OnHandleCreated(e)
      DarkUI.DarkTitleBar(Me, DarkUI.Sidebar)
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' Closing while a clean runs: the clean works on a background thread that would be killed on exit,
   ' skipping AfterClean (e.g. Windows Update services left stopped). Ask, then stop it safely.
   Private stopping As Boolean          ' Stop/Exit chosen, waiting for the clean to stop
   Private stopDone As Boolean          ' clean stopped: the next Close goes through

   Private Async Sub frmSysPurge_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
      If stopDone OrElse Not CleanerList.AnyRunning Then Return

      ' Windows is shutting down / logging off: no time to ask. Stop and give the clean a moment
      ' to finish the current file and restart services.
      If e.CloseReason = CloseReason.WindowsShutDown OrElse e.CloseReason = CloseReason.TaskManagerClosing Then
         CleanerList.StopAll()
         Try
            CleanerList.WhenAllStopped().Wait(TimeSpan.FromSeconds(20))
         Catch
         End Try
         Return
      End If

      e.Cancel = True
      If stopping Then Return                        ' already stopping: the form closes when done

      Dim answer = DarkDialog.Ask(Me, "A clean is in progress",
                                  "Stop/Exit stops after the current file, restarts any services the clean " &
                                  "stopped, then closes SysPurge." & vbCrLf & vbCrLf &
                                  "Resume keeps cleaning.",
                                  "Stop/Exit", "Resume")
      If answer <> DialogResult.OK Then Return

      ' The clean may have finished while the dialog was open
      If Not CleanerList.AnyRunning Then
         BeginInvoke(New Action(AddressOf Close))
         Return
      End If

      stopping = True
      Text = appTitle & " - stopping the clean..."
      UseWaitCursor = True
      mainPanel.Enabled = False
      nav.Enabled = False

      CleanerList.StopAll()
      Try
         Await CleanerList.WhenAllStopped()
      Catch
         ' errors are logged by the clean itself
      End Try

      ' Queued, so the pages finish their own clean-up (re-enable buttons) before the form closes
      stopDone = True
      BeginInvoke(New Action(AddressOf Close))
   End Sub

   Private Sub nav_ItemClicked(key As String) Handles nav.ItemClicked
      If key = "about" Then
         ShowAbout()
         Return
      End If
      Dim info = pages.FirstOrDefault(Function(p) p.Key = key)
      If info IsNot Nothing Then ProcessOptions(info.GetForm())
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' About: the existing dialog with dark colours
   Private Sub ShowAbout()
      Dim dlg = frmAbout
      dlg.BackColor = DarkUI.Sidebar
      For Each c As Control In dlg.Controls
         c.ForeColor = DarkUI.Text
         Dim lnk = TryCast(c, LinkLabel)
         If lnk IsNot Nothing Then
            lnk.LinkColor = DarkUI.Accent
            lnk.ActiveLinkColor = DarkUI.Blend(DarkUI.Accent, Color.White, 0.3F)
            lnk.VisitedLinkColor = DarkUI.Accent
         End If
      Next
      If dlg.IsHandleCreated Then
         DarkUI.DarkTitleBar(dlg, DarkUI.Sidebar)
      Else
         AddHandler dlg.HandleCreated, Sub() DarkUI.DarkTitleBar(dlg, DarkUI.Sidebar)
      End If
      dlg.ShowDialog(Me)
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' Keyboard: Ctrl+1..4 switch pages
   Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
      Dim pressed = keyData And Keys.KeyCode
      If (keyData And Keys.Modifiers) = Keys.Control AndAlso pressed >= Keys.D1 AndAlso pressed < Keys.D1 + pages.Count Then
         ProcessOptions(pages(pressed - Keys.D1).GetForm())
         Return True
      End If
      Return MyBase.ProcessCmdKey(msg, keyData)
   End Function

   '-----------------------------------------------------------------------------------------------
   ' Painting: brand, elevation status, rounded main panel, header divider
   Private Sub pnlBrand_Paint(sender As Object, e As PaintEventArgs) Handles pnlBrand.Paint
      Dim g = e.Graphics
      If Me.Icon IsNot Nothing Then
         Using ico As New Icon(Me.Icon, 32, 32), bmp = ico.ToBitmap()
            g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic
            g.DrawImage(bmp, New Rectangle(20, 19, 24, 24))
         End Using
      End If
      DarkUI.DrawLeft(g, appName, DarkUI.Label, New Rectangle(52, 18, 120, 26), DarkUI.Text)
      DarkUI.DrawLeft(g, appVersion, DarkUI.Small, New Rectangle(52 + TextRenderer.MeasureText(appName, DarkUI.Label).Width + 2, 19, 60, 26), DarkUI.TextMuted)
      Using pen As New Pen(DarkUI.Divider)
         g.DrawLine(pen, 0, pnlBrand.Height - 1, pnlBrand.Width, pnlBrand.Height - 1)
      End Using
   End Sub

   Private Sub pnlStatus_Paint(sender As Object, e As PaintEventArgs) Handles pnlStatus.Paint
      Dim g = e.Graphics
      Using pen As New Pen(DarkUI.Divider)
         g.DrawLine(pen, 0, 0, pnlStatus.Width, 0)
      End Using
      Dim admin = IsAppElevated()
      g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
      Using b As New SolidBrush(If(admin, DarkUI.Success, DarkUI.Warning))
         g.FillEllipse(b, 24, 22, 8, 8)
      End Using
      DarkUI.DrawLeft(g, If(admin, "Administrator", "Standard user"), DarkUI.Label, New Rectangle(42, 14, 160, 22), DarkUI.Text)
      DarkUI.DrawLeft(g, If(admin, "All items available", "Some items are hidden"), DarkUI.Small, New Rectangle(42, 34, 160, 18), DarkUI.TextMuted)
   End Sub

   Private Sub mainPanel_Paint(sender As Object, e As PaintEventArgs) Handles mainPanel.Paint
      e.Graphics.Clear(DarkUI.Sidebar)
      DarkUI.Box(e.Graphics, New RectangleF(0.5F, 0.5F, mainPanel.Width - 2, mainPanel.Height - 2), 12, DarkUI.Main, DarkUI.MainBorder)
   End Sub

   Private Sub mainPanel_Resize(sender As Object, e As EventArgs) Handles mainPanel.Resize
      mainPanel.Invalidate()
   End Sub

   Private Sub pnlHeader_Paint(sender As Object, e As PaintEventArgs) Handles pnlHeader.Paint
      Using pen As New Pen(DarkUI.Divider)
         e.Graphics.DrawLine(pen, 0, pnlHeader.Height - 1, pnlHeader.Width, pnlHeader.Height - 1)
      End Using
   End Sub

End Class
