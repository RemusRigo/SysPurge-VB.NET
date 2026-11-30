'--------------------------------------------------------------------------------------------------
' SysPurge: Theme\SideNav.vb: sidebar navigation (icon + label rows, separators)
'    © 2026 Remus Rigo
'       v1.0.20261130
'--------------------------------------------------------------------------------------------------

Imports System.ComponentModel
Imports System.Drawing.Drawing2D

''' <summary>Sidebar navigation: icon + label rows, groups separated by full-width lines.</summary>
Public Class SideNav
      Inherits Control

      Public Class Item
         Public Key As String = ""
         Public Text As String = ""
         Public Glyph As String = ""
         Public Icon As Image
         Public IsSeparator As Boolean
      End Class

      Private Const RowH As Integer = 38
      Private Shared ReadOnly GlyphFont As New Font(DarkUI.IconFontName, 10.5F)
      Private ReadOnly _items As New List(Of Item)
      Private _hoverIndex As Integer = -1
      Private _selectedKey As String = ""

      Public Event ItemClicked(key As String)

      Public Sub New()
         SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or
               ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
         BackColor = DarkUI.Sidebar
         Font = DarkUI.Body
         Cursor = Cursors.Hand
      End Sub

      Public Sub Add(it As Item)
         _items.Add(it)
         Invalidate()
      End Sub

      <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
      Public Property SelectedKey As String
         Get
            Return _selectedKey
         End Get
         Set(value As String)
            _selectedKey = value
            Invalidate()
         End Set
      End Property

      Private Function RowRect(i As Integer) As Rectangle
         Dim y = 10
         For k = 0 To i - 1
            y += If(_items(k).IsSeparator, 25, RowH + 2)
         Next
         Return If(_items(i).IsSeparator, New Rectangle(0, y, Width, 25), New Rectangle(12, y, Width - 24, RowH))
      End Function

      Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
         Dim idx = -1
         For i = 0 To _items.Count - 1
            If Not _items(i).IsSeparator AndAlso RowRect(i).Contains(e.Location) Then idx = i
         Next
         If idx <> _hoverIndex Then
            _hoverIndex = idx
            Invalidate()
         End If
         MyBase.OnMouseMove(e)
      End Sub

      Protected Overrides Sub OnMouseLeave(e As EventArgs)
         _hoverIndex = -1
         Invalidate()
         MyBase.OnMouseLeave(e)
      End Sub

      Protected Overrides Sub OnMouseClick(e As MouseEventArgs)
         MyBase.OnMouseClick(e)
         If e.Button = MouseButtons.Left AndAlso _hoverIndex >= 0 Then RaiseEvent ItemClicked(_items(_hoverIndex).Key)
      End Sub

      Protected Overrides Sub OnPaint(e As PaintEventArgs)
         Dim g = e.Graphics
         g.Clear(DarkUI.Sidebar)
         For i = 0 To _items.Count - 1
            Dim it = _items(i)
            Dim r = RowRect(i)
            If it.IsSeparator Then
               Using pen As New Pen(DarkUI.Divider)
                  g.DrawLine(pen, 0, r.Y + 12, Width, r.Y + 12)
               End Using
               Continue For
            End If
            Dim isSel = it.Key = _selectedKey
            If isSel OrElse i = _hoverIndex Then DarkUI.Box(g, r, 6, If(isSel, DarkUI.Selected, DarkUI.Hover), Color.Empty)
            If it.Icon IsNot Nothing Then
               g.InterpolationMode = InterpolationMode.HighQualityBicubic
               g.DrawImage(it.Icon, New Rectangle(r.X + 10, r.Y + (r.Height - 18) \ 2, 18, 18))
            Else
               DarkUI.DrawCentered(g, it.Glyph, GlyphFont, New Rectangle(r.X + 6, r.Y, 26, r.Height), If(isSel, DarkUI.Text, DarkUI.TextMuted))
            End If
            DarkUI.DrawLeft(g, it.Text, Font, New Rectangle(r.X + 40, r.Y, r.Width - 48, r.Height),
                    If(isSel OrElse i = _hoverIndex, DarkUI.Text, DarkUI.TextSoft))
         Next
      End Sub

   End Class

