'--------------------------------------------------------------------------------------------------
' SysPurge: Theme\DarkMenuRenderer.vb : dark context menus
'    © 2026 Remus Rigo
'       v1.0.20261130
'--------------------------------------------------------------------------------------------------

''' <summary>Dark context menus.</summary>
Public Class DarkMenuRenderer
   Inherits ToolStripProfessionalRenderer

   Public Sub New()
      MyBase.New(New DarkColorTable())
      RoundedEdges = False
   End Sub

   Protected Overrides Sub OnRenderItemText(e As ToolStripItemTextRenderEventArgs)
      e.TextColor = If(e.Item.Enabled, DarkUI.Text, DarkUI.TextMuted)
      MyBase.OnRenderItemText(e)
   End Sub

End Class
