'--------------------------------------------------------------------------------------------------
' SysPurge: Theme\DarkColorTable.vb: colours for the dark menu renderer
'    © 2026 Remus Rigo
'       v1.0.20261129
'--------------------------------------------------------------------------------------------------

''' <summary>Colours shared by the dark menu and strip renderers.</summary>
Friend Class DarkColorTable
   Inherits ProfessionalColorTable

   Public Overrides ReadOnly Property ToolStripDropDownBackground As Color
      Get
         Return Color.FromArgb(30, 30, 30)
      End Get
   End Property
   Public Overrides ReadOnly Property ImageMarginGradientBegin As Color
      Get
         Return Color.FromArgb(30, 30, 30)
      End Get
   End Property
   Public Overrides ReadOnly Property ImageMarginGradientMiddle As Color
      Get
         Return Color.FromArgb(30, 30, 30)
      End Get
   End Property
   Public Overrides ReadOnly Property ImageMarginGradientEnd As Color
      Get
         Return Color.FromArgb(30, 30, 30)
      End Get
   End Property
   Public Overrides ReadOnly Property MenuBorder As Color
      Get
         Return Color.FromArgb(52, 52, 52)
      End Get
   End Property
   Public Overrides ReadOnly Property MenuItemBorder As Color
      Get
         Return Color.FromArgb(44, 44, 44)
      End Get
   End Property
   Public Overrides ReadOnly Property MenuItemSelected As Color
      Get
         Return Color.FromArgb(44, 44, 44)
      End Get
   End Property
   Public Overrides ReadOnly Property SeparatorDark As Color
      Get
         Return Color.FromArgb(48, 48, 48)
      End Get
   End Property
   Public Overrides ReadOnly Property SeparatorLight As Color
      Get
         Return Color.FromArgb(30, 30, 30)
      End Get
   End Property

End Class
