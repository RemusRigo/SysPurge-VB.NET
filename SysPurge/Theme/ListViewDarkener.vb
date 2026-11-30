'--------------------------------------------------------------------------------------------------
' SysPurge: Theme\ListViewDarkener.vb: readable group headings, no column lines (ListView subclass)
'    © 2026 Remus Rigo
'       v1.0.20261130
'--------------------------------------------------------------------------------------------------

Imports System.Reflection
Imports System.Runtime.InteropServices

''' <summary>
''' Subclasses a ListView to
'''    - draw group headings itself (the dark Explorer theme draws them in unreadable dark blue)
'''    - paint over the thin column lines some themes draw down the whole list
''' </summary>
Friend Class ListViewDarkener
   Inherits NativeWindow

   <StructLayout(LayoutKind.Sequential)>
   Private Structure RECT
      Public Left, Top, Right, Bottom As Integer
   End Structure

   <StructLayout(LayoutKind.Sequential)>
   Private Structure NMHDR
      Public hwndFrom As IntPtr
      Public idFrom As UIntPtr
      Public code As Integer
   End Structure

   <StructLayout(LayoutKind.Sequential)>
   Private Structure NMCUSTOMDRAW
      Public hdr As NMHDR
      Public dwDrawStage As Integer
      Public hdc As IntPtr
      Public rc As RECT
      Public dwItemSpec As UIntPtr
      Public uItemState As Integer
      Public lItemlParam As IntPtr
   End Structure

   <StructLayout(LayoutKind.Sequential)>
   Private Structure NMLVCUSTOMDRAW
      Public nmcd As NMCUSTOMDRAW
      Public clrText As Integer
      Public clrTextBk As Integer
      Public iSubItem As Integer
      Public dwItemType As Integer
      Public clrFace As Integer
      Public iIconEffect As Integer
      Public iIconPhase As Integer
      Public iPartId As Integer
      Public iStateId As Integer
      Public rcText As RECT
      Public uAlign As Integer
   End Structure

   <DllImport("user32.dll")>
   Private Shared Function GetWindowRect(hWnd As IntPtr, ByRef r As RECT) As Boolean
   End Function

   <DllImport("user32.dll")>
   Private Shared Function GetScrollPos(hWnd As IntPtr, bar As Integer) As Integer
   End Function

   Private Const WM_PAINT As Integer = &HF
   Private Const WM_REFLECT_NOTIFY As Integer = &H204E
   Private Const NM_CUSTOMDRAW As Integer = -12
   Private Const CDDS_PREPAINT As Integer = 1
   Private Const LVCDI_GROUP As Integer = 1
   Private Const CDRF_SKIPDEFAULT As Integer = 4

   ' ListViewGroup.ID is internal (it is the native group id); read it once by reflection
   Private Shared ReadOnly GroupIdProperty As PropertyInfo =
      GetType(ListViewGroup).GetProperty("ID", BindingFlags.NonPublic Or BindingFlags.Instance)

   Private ReadOnly lv As ListView
   Private headingFont As Font

   Public Sub New(listView As ListView)
      lv = listView
      If lv.IsHandleCreated Then AssignHandle(lv.Handle)
      AddHandler lv.HandleCreated, Sub() AssignHandle(lv.Handle)
      AddHandler lv.HandleDestroyed, Sub() ReleaseHandle()
   End Sub

   Protected Overrides Sub WndProc(ByRef m As Message)
      If m.Msg = WM_REFLECT_NOTIFY AndAlso TryDrawGroupHeading(m) Then Return
      If m.Msg = WM_PAINT Then
         MyBase.WndProc(m)
         HideColumnLines()
         Return
      End If
      MyBase.WndProc(m)
   End Sub

   Private Function TryDrawGroupHeading(ByRef m As Message) As Boolean
      If GroupIdProperty Is Nothing Then Return False
      Dim hdr = CType(Marshal.PtrToStructure(m.LParam, GetType(NMHDR)), NMHDR)
      If hdr.code <> NM_CUSTOMDRAW Then Return False
      Dim cd = CType(Marshal.PtrToStructure(m.LParam, GetType(NMLVCUSTOMDRAW)), NMLVCUSTOMDRAW)
      If cd.dwItemType <> LVCDI_GROUP OrElse cd.nmcd.dwDrawStage <> CDDS_PREPAINT Then Return False

      Dim id = CInt(cd.nmcd.dwItemSpec.ToUInt32())
      Dim grp = lv.Groups.Cast(Of ListViewGroup)().FirstOrDefault(Function(x) CInt(GroupIdProperty.GetValue(x, Nothing)) = id)
      If grp Is Nothing Then Return False

      If headingFont Is Nothing Then headingFont = New Font(lv.Font, FontStyle.Bold)
      Using g = Graphics.FromHdc(cd.nmcd.hdc), b As New SolidBrush(lv.BackColor)
         Dim r = Rectangle.FromLTRB(cd.rcText.Left, cd.rcText.Top, cd.rcText.Right, cd.rcText.Bottom)
         g.FillRectangle(b, r)
         TextRenderer.DrawText(g, grp.Header, headingFont, New Rectangle(r.X + 6, r.Y, r.Width - 6, r.Height), DarkUI.TextSoft,
                               TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine Or
                               TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
      End Using
      m.Result = New IntPtr(CDRF_SKIPDEFAULT)
      Return True
   End Function

   ''' <summary>
   ''' Paints the list background colour over the column boundaries (below the header), down the
   ''' whole list, never over group headings (they span all columns).
   ''' The theme draws these lines as part of the background. Covering the full height after every
   ''' paint (not just the area Windows reported as updated) also removes lines left by a repaint
   ''' that covered more than that area, e.g. while a clean updates the rows.
   ''' </summary>
   Private Sub HideColumnLines()
      If lv.View <> View.Details OrElse lv.Columns.Count = 0 Then Return
      Dim top = 0
      Dim header = DarkUI.HeaderHandle(lv)
      If header <> IntPtr.Zero Then
         Dim hr As RECT
         GetWindowRect(header, hr)
         top = hr.Bottom - hr.Top
      End If
      Using area As New Region(New Rectangle(0, top, lv.ClientSize.Width, Math.Max(0, lv.ClientSize.Height - top)))
         If GroupIdProperty IsNot Nothing Then
            For Each grp As ListViewGroup In lv.Groups
               ' empty groups are hidden, but still report a heading rectangle: skip them
               If grp.Items.Count = 0 Then Continue For
               ' exact heading rectangle of the group (LVM_GETGROUPRECT, LVGGR_HEADER)
               Const LVM_GETGROUPRECT As Integer = &H1062
               Dim gr As New RECT With {.Top = 1}
               If SendMessageRect(lv.Handle, LVM_GETGROUPRECT, New IntPtr(CInt(GroupIdProperty.GetValue(grp, Nothing))), gr) <> IntPtr.Zero Then
                  area.Exclude(Rectangle.FromLTRB(gr.Left, gr.Top, gr.Right, gr.Bottom))
               End If
            Next
         End If
         Dim x = -GetScrollPos(lv.Handle, 0)      ' SB_HORZ
         Using g = Graphics.FromHwnd(lv.Handle), b As New SolidBrush(lv.BackColor)
            g.Clip = area
            For Each col In lv.Columns.Cast(Of ColumnHeader)().OrderBy(Function(c) c.DisplayIndex)
               x += col.Width
               g.FillRectangle(b, x - 2, top, 3, lv.ClientSize.Height - top)
            Next
         End Using
      End Using
   End Sub

   <DllImport("user32.dll", EntryPoint:="SendMessageW")>
   Private Shared Function SendMessageRect(hWnd As IntPtr, msg As Integer, wParam As IntPtr, ByRef r As RECT) As IntPtr
   End Function

End Class
