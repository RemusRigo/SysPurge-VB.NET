'--------------------------------------------------------------------------------------------------
' SysPurge: Theme\DarkButton.vb: rounded dark buttons
'    © 2026 Remus Rigo
'       v1.0.20261130
'--------------------------------------------------------------------------------------------------

Imports System.Drawing.Drawing2D

''' <summary>
''' Paints a standard Button as a rounded dark button: the blue pill (app icon blue) when DarkSkin.IsPrimary, otherwise a dark grey one.
''' Hover, pressed, focus and disabled states included.
''' </summary>
Public NotInheritable Class DarkButton

   Private Sub New()
   End Sub

   Public Shared Sub Attach(btn As Button)
      btn.FlatStyle = FlatStyle.Flat
      btn.FlatAppearance.BorderSize = 0
      btn.FlatAppearance.MouseOverBackColor = DarkUI.Main
      btn.FlatAppearance.MouseDownBackColor = DarkUI.Main
      btn.UseVisualStyleBackColor = False
      btn.BackColor = DarkUI.Main
      btn.Font = DarkUI.Label
      btn.Cursor = Cursors.Hand
      AddHandler btn.Paint, AddressOf PaintButton
      ' Repaint on every state change (hover, press, focus)
      AddHandler btn.MouseEnter, Sub() btn.Invalidate()
      AddHandler btn.MouseLeave, Sub() btn.Invalidate()
      AddHandler btn.MouseDown, Sub() btn.Invalidate()
      AddHandler btn.MouseUp, Sub() btn.Invalidate()
      AddHandler btn.GotFocus, Sub() btn.Invalidate()
      AddHandler btn.LostFocus, Sub() btn.Invalidate()
   End Sub

   Private Shared Sub PaintButton(sender As Object, e As PaintEventArgs)
      Dim btn = DirectCast(sender, Button)
      Dim g = e.Graphics
      g.Clear(btn.Parent.BackColor)                     ' paint over the stock flat button
      g.SmoothingMode = SmoothingMode.AntiAlias

      Dim hover = btn.Enabled AndAlso btn.ClientRectangle.Contains(btn.PointToClient(Control.MousePosition))
      Dim pressed = hover AndAlso Control.MouseButtons = MouseButtons.Left
      Dim r As New RectangleF(0.5F, 0.5F, btn.Width - 2, btn.Height - 2)
      Dim primary = DarkSkin.IsPrimary(btn)
      Dim textColor As Color

      If Not btn.Enabled Then
         DarkUI.Box(g, r, 7, DarkUI.ButtonFill, Color.Empty)
         textColor = DarkUI.TextMuted
      ElseIf primary Then
         ' blue from the app icon, light at the top, deep at the bottom (like the icon)
         Dim top = If(pressed, DarkUI.BrandDeep, If(hover, DarkUI.Blend(DarkUI.Brand, Color.White, 0.12F), DarkUI.Brand))
         Using p = DarkUI.RoundedRect(r, 7), b As New LinearGradientBrush(RectangleF.Inflate(r, 1, 1), top, DarkUI.BrandDeep, 90.0F)
            g.FillPath(b, p)
         End Using
         textColor = Color.White
      Else
         Dim fill = If(pressed, DarkUI.Selected, If(hover, DarkUI.Blend(DarkUI.ButtonFill, Color.White, 0.06F), DarkUI.ButtonFill))
         DarkUI.Box(g, r, 7, fill, DarkUI.Blend(DarkUI.ButtonFill, Color.White, 0.08F))
         textColor = DarkUI.Text
      End If

      If btn.Focused AndAlso btn.Enabled Then           ' keyboard focus ring
         DarkUI.Box(g, RectangleF.Inflate(r, -2, -2), 6, Color.Empty, DarkUI.Blend(DarkUI.BrandLight, Color.White, 0.45F))
      End If
      DarkUI.DrawCentered(g, btn.Text, btn.Font, btn.ClientRectangle, textColor)
   End Sub

End Class
