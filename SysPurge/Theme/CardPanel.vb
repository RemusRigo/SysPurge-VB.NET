'--------------------------------------------------------------------------------------------------
' SysPurge: Theme\CardPanel.vb: flat dark card with a hairline border (holds the ListView)
'    © 2026 Remus Rigo
'       v1.0.20261130
'--------------------------------------------------------------------------------------------------

Public Class CardPanel
   Inherits Panel

   Public Sub New()
      SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or
               ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
      BackColor = DarkUI.Card
   End Sub

   Protected Overrides Sub OnPaintBackground(e As PaintEventArgs)
      e.Graphics.Clear(If(Parent IsNot Nothing, Parent.BackColor, DarkUI.Main))
      DarkUI.Box(e.Graphics, New RectangleF(0.5F, 0.5F, Width - 2, Height - 2), 10, DarkUI.Card, DarkUI.MainBorder)
   End Sub

End Class