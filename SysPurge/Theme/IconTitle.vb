'--------------------------------------------------------------------------------------------------
' SysPurge: Theme\IconTile: rounded square with an icon (page header)
'    © 2026 Remus Rigo
'       v1.0.20261130
'--------------------------------------------------------------------------------------------------

Imports System.ComponentModel
Imports System.Drawing.Drawing2D

''' <summary>Rounded square with an image or glyph (page header icon).</summary>
Public Class IconTile
   Inherits Control

   Public Sub New()
      SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or
               ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
      Size = New Size(38, 38)
   End Sub

   <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
   Public Property Icon As Image

   Protected Overrides Sub OnPaint(e As PaintEventArgs)
      Dim g = e.Graphics
      g.Clear(If(Parent IsNot Nothing, Parent.BackColor, DarkUI.Main))
      DarkUI.Box(g, New RectangleF(0.5F, 0.5F, Width - 2, Height - 2), 8, Color.FromArgb(32, 32, 32), Color.FromArgb(48, 48, 48))
      If Icon IsNot Nothing Then
         g.InterpolationMode = InterpolationMode.HighQualityBicubic
         Dim s = Height \ 2
         g.DrawImage(Icon, New Rectangle((Width - s) \ 2, (Height - s) \ 2, s, s))
      End If
   End Sub

End Class
