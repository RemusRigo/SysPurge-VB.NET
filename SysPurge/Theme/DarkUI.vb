'--------------------------------------------------------------------------------------------------
' SysPurge: DarkUI.vb - dark theme: colours, fonts and drawing helpers
'    © 2026 Remus Rigo
'       v1.1.20261130
'--------------------------------------------------------------------------------------------------

Imports System.Drawing.Drawing2D
Imports System.Drawing.Text
Imports SysPurge.API

Public NotInheritable Class DarkUI

   Private Sub New()
   End Sub

   ' Surfaces
   Public Shared ReadOnly Sidebar As Color = Color.FromArgb(27, 27, 27)
   Public Shared ReadOnly Main As Color = Color.FromArgb(21, 21, 21)
   Public Shared ReadOnly MainBorder As Color = Color.FromArgb(44, 44, 44)
   Public Shared ReadOnly Card As Color = Color.FromArgb(25, 25, 25)
   Public Shared ReadOnly Hover As Color = Color.FromArgb(34, 34, 34)
   Public Shared ReadOnly Selected As Color = Color.FromArgb(40, 40, 40)
   Public Shared ReadOnly Divider As Color = Color.FromArgb(40, 40, 40)
   Public Shared ReadOnly ButtonFill As Color = Color.FromArgb(44, 44, 44)

   ' Text
   Public Shared ReadOnly Text As Color = Color.FromArgb(238, 238, 238)
   Public Shared ReadOnly TextSoft As Color = Color.FromArgb(178, 178, 178)
   Public Shared ReadOnly TextMuted As Color = Color.FromArgb(118, 118, 118)

   ' Accents
   Public Shared ReadOnly Accent As Color = Color.FromArgb(139, 92, 246)
   Public Shared ReadOnly AccentDeep As Color = Color.FromArgb(118, 60, 232)
   Public Shared ReadOnly Success As Color = Color.FromArgb(52, 199, 112)
   Public Shared ReadOnly Warning As Color = Color.FromArgb(240, 170, 60)

   ' Brand blue, from the app icon (Res\Icon01.ico: top, middle and bottom of its gradient)
   Public Shared ReadOnly BrandLight As Color = Color.FromArgb(86, 167, 243)
   Public Shared ReadOnly Brand As Color = Color.FromArgb(39, 114, 212)
   Public Shared ReadOnly BrandDeep As Color = Color.FromArgb(21, 73, 180)

   Public Const IconFontName As String = "Segoe MDL2 Assets"

   ' Fonts: Windows 11's Segoe UI Variable when installed, Segoe UI otherwise
   Private Shared ReadOnly Families As New HashSet(Of String)(
      New InstalledFontCollection().Families.Select(Function(f) f.Name), StringComparer.OrdinalIgnoreCase)

   Public Shared Function MakeFont(preferred As String, fallback As String, size As Single) As Font
      Return New Font(If(Families.Contains(preferred), preferred, fallback), size)
   End Function

   Public Shared ReadOnly Body As Font = MakeFont("Segoe UI Variable Text", "Segoe UI", 9.5F)
   Public Shared ReadOnly Small As Font = MakeFont("Segoe UI Variable Text", "Segoe UI", 8.75F)
   Public Shared ReadOnly Label As Font = MakeFont("Segoe UI Variable Text Semibold", "Segoe UI Semibold", 10.0F)
   Public Shared ReadOnly Title As Font = MakeFont("Segoe UI Variable Display Semib", "Segoe UI Semibold", 13.0F)

   Public Shared Function RoundedRect(r As RectangleF, radius As Single) As GraphicsPath
      Dim path As New GraphicsPath()
      Dim dia = Math.Min(radius * 2, Math.Min(r.Width, r.Height))
      If dia <= 0.5F Then
         path.AddRectangle(r)
         Return path
      End If
      path.AddArc(r.X, r.Y, dia, dia, 180, 90)
      path.AddArc(r.Right - dia, r.Y, dia, dia, 270, 90)
      path.AddArc(r.Right - dia, r.Bottom - dia, dia, dia, 0, 90)
      path.AddArc(r.X, r.Bottom - dia, dia, dia, 90, 90)
      path.CloseFigure()
      Return path
   End Function

   ''' <summary>Rounded box with fill and 1px border (Color.Empty = skip).</summary>
   Public Shared Sub Box(g As Graphics, r As RectangleF, radius As Single, fill As Color, border As Color)
      g.SmoothingMode = SmoothingMode.AntiAlias
      Using p = RoundedRect(r, radius)
         If fill.A > 0 Then
            Using b As New SolidBrush(fill)
               g.FillPath(b, p)
            End Using
         End If
         If border.A > 0 Then
            Using pen As New Pen(border)
               g.DrawPath(pen, p)
            End Using
         End If
      End Using
   End Sub

   Public Shared Sub DrawCentered(g As Graphics, txt As String, font As Font, bounds As Rectangle, color As Color)
      TextRenderer.DrawText(g, txt, font, bounds, color,
                            TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or
                            TextFormatFlags.NoPadding Or TextFormatFlags.SingleLine Or TextFormatFlags.NoPrefix)
   End Sub

   Public Shared Sub DrawLeft(g As Graphics, txt As String, font As Font, bounds As Rectangle, color As Color)
      TextRenderer.DrawText(g, txt, font, bounds, color,
                            TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding Or
                            TextFormatFlags.SingleLine Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
   End Sub

   Public Shared Function Blend(a As Color, b As Color, t As Single) As Color
      Return Color.FromArgb(CInt(a.R + (CInt(b.R) - a.R) * t), CInt(a.G + (CInt(b.G) - a.G) * t), CInt(a.B + (CInt(b.B) - a.B) * t))
   End Function

   ''' <summary>
   ''' Dark scrollbars and column header for a ListView (Windows 10 1809+).
   ''' The "Explorer" dark theme draws no column lines; its dark-blue group headings are
   ''' replaced by ListViewDarkener.
   ''' </summary>
   Public Shared Sub DarkListView(lv As ListView)
      If Not lv.IsHandleCreated Then Return
      SetWindowTheme(lv.Handle, "DarkMode_Explorer", Nothing)
      Dim header = HeaderHandle(lv)
      If header <> IntPtr.Zero Then SetWindowTheme(header, "DarkMode_ItemsView", Nothing)
   End Sub

   Friend Shared Function HeaderHandle(lv As ListView) As IntPtr
      Const LVM_GETHEADER As Integer = &H101F
      Return SendMessage(lv.Handle, LVM_GETHEADER, IntPtr.Zero, IntPtr.Zero)
   End Function

   ''' <summary>Stops a control (and its children) from drawing until ResumeDrawing.</summary>
   Public Shared Sub SuspendDrawing(ctl As Control)
      If ctl.IsHandleCreated Then SendMessage(ctl.Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero)
   End Sub

   ''' <summary>Turns drawing back on and repaints the control and all children at once.</summary>
   Public Shared Sub ResumeDrawing(ctl As Control)
      If Not ctl.IsHandleCreated Then Return
      SendMessage(ctl.Handle, WM_SETREDRAW, New IntPtr(1), IntPtr.Zero)
      Const RDW_INVALIDATE = &H1, RDW_ERASE = &H4, RDW_ALLCHILDREN = &H80, RDW_UPDATENOW = &H100, RDW_FRAME = &H400
      RedrawWindow(ctl.Handle, IntPtr.Zero, IntPtr.Zero, RDW_INVALIDATE Or RDW_ERASE Or RDW_ALLCHILDREN Or RDW_UPDATENOW Or RDW_FRAME)
   End Sub

   ''' <summary>Dark native title bar; on Windows 11 also the caption colour.</summary>
   Public Shared Sub DarkTitleBar(f As Form, caption As Color)
      If Not f.IsHandleCreated Then Return
      Dim dark = 1
      Dim c = caption.R Or (CInt(caption.G) << 8) Or (CInt(caption.B) << 16)
      DwmSetWindowAttribute(f.Handle, 20, dark, 4)
      DwmSetWindowAttribute(f.Handle, 35, c, 4)
   End Sub

End Class
