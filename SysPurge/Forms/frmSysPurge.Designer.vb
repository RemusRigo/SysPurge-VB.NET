<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmSysPurge
   Inherits System.Windows.Forms.Form

   'Form overrides dispose to clean up the component list.
   <System.Diagnostics.DebuggerNonUserCode()> _
   Protected Overrides Sub Dispose(ByVal disposing As Boolean)
      Try
         If disposing AndAlso components IsNot Nothing Then
            components.Dispose()
         End If
      Finally
         MyBase.Dispose(disposing)
      End Try
   End Sub

   'Required by the Windows Form Designer
   Private components As System.ComponentModel.IContainer

   'NOTE: The following procedure is required by the Windows Form Designer
   'It can be modified using the Windows Form Designer.
   'Do not modify it using the code editor.
   <System.Diagnostics.DebuggerStepThrough()> _
   Private Sub InitializeComponent()
      Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmSysPurge))
      sidebar = New Panel()
      nav = New SideNav()
      pnlStatus = New Panel()
      pnlBrand = New Panel()
      pnlMainHost = New Panel()
      mainPanel = New Panel()
      host = New Panel()
      pnlHeader = New Panel()
      headerIcon = New IconTile()
      lblTitle = New Label()
      lblSubtitle = New Label()
      sidebar.SuspendLayout()
      pnlMainHost.SuspendLayout()
      mainPanel.SuspendLayout()
      pnlHeader.SuspendLayout()
      SuspendLayout()
      ' 
      ' sidebar
      ' 
      sidebar.Controls.Add(nav)
      sidebar.Controls.Add(pnlStatus)
      sidebar.Controls.Add(pnlBrand)
      sidebar.Dock = DockStyle.Left
      sidebar.Location = New Point(0, 0)
      sidebar.Margin = New Padding(4, 3, 4, 3)
      sidebar.Name = "sidebar"
      sidebar.Size = New Size(245, 738)
      sidebar.TabIndex = 0
      ' 
      ' nav
      ' 
      nav.BackColor = Color.FromArgb(CByte(27), CByte(27), CByte(27))
      nav.Dock = DockStyle.Fill
      nav.Font = New Font("Segoe UI Variable Text", 9.5F)
      nav.Location = New Point(0, 72)
      nav.Margin = New Padding(4, 3, 4, 3)
      nav.Name = "nav"
      nav.Size = New Size(245, 592)
      nav.TabIndex = 0
      ' 
      ' pnlStatus
      ' 
      pnlStatus.Dock = DockStyle.Bottom
      pnlStatus.Location = New Point(0, 664)
      pnlStatus.Margin = New Padding(4, 3, 4, 3)
      pnlStatus.Name = "pnlStatus"
      pnlStatus.Size = New Size(245, 74)
      pnlStatus.TabIndex = 1
      ' 
      ' pnlBrand
      ' 
      pnlBrand.Dock = DockStyle.Top
      pnlBrand.Location = New Point(0, 0)
      pnlBrand.Margin = New Padding(4, 3, 4, 3)
      pnlBrand.Name = "pnlBrand"
      pnlBrand.Size = New Size(245, 72)
      pnlBrand.TabIndex = 2
      ' 
      ' pnlMainHost
      ' 
      pnlMainHost.Controls.Add(mainPanel)
      pnlMainHost.Dock = DockStyle.Fill
      pnlMainHost.Location = New Point(245, 0)
      pnlMainHost.Margin = New Padding(4, 3, 4, 3)
      pnlMainHost.Name = "pnlMainHost"
      pnlMainHost.Padding = New Padding(0, 14, 14, 14)
      pnlMainHost.Size = New Size(968, 738)
      pnlMainHost.TabIndex = 1
      ' 
      ' mainPanel
      ' 
      mainPanel.Controls.Add(host)
      mainPanel.Controls.Add(pnlHeader)
      mainPanel.Dock = DockStyle.Fill
      mainPanel.Location = New Point(0, 14)
      mainPanel.Margin = New Padding(4, 3, 4, 3)
      mainPanel.Name = "mainPanel"
      mainPanel.Padding = New Padding(6, 6, 6, 6)
      mainPanel.Size = New Size(954, 710)
      mainPanel.TabIndex = 0
      ' 
      ' host
      ' 
      host.Dock = DockStyle.Fill
      host.Location = New Point(6, 84)
      host.Margin = New Padding(4, 3, 4, 3)
      host.Name = "host"
      host.Size = New Size(942, 620)
      host.TabIndex = 0
      ' 
      ' pnlHeader
      ' 
      pnlHeader.Controls.Add(headerIcon)
      pnlHeader.Controls.Add(lblTitle)
      pnlHeader.Controls.Add(lblSubtitle)
      pnlHeader.Dock = DockStyle.Top
      pnlHeader.Location = New Point(6, 6)
      pnlHeader.Margin = New Padding(4, 3, 4, 3)
      pnlHeader.Name = "pnlHeader"
      pnlHeader.Size = New Size(942, 78)
      pnlHeader.TabIndex = 1
      ' 
      ' headerIcon
      ' 
      headerIcon.Location = New Point(21, 17)
      headerIcon.Margin = New Padding(4, 3, 4, 3)
      headerIcon.Name = "headerIcon"
      headerIcon.Size = New Size(44, 44)
      headerIcon.TabIndex = 0
      ' 
      ' lblTitle
      ' 
      lblTitle.AutoSize = True
      lblTitle.Location = New Point(77, 15)
      lblTitle.Margin = New Padding(4, 0, 4, 0)
      lblTitle.Name = "lblTitle"
      lblTitle.Size = New Size(30, 15)
      lblTitle.TabIndex = 1
      lblTitle.Text = "Title"
      ' 
      ' lblSubtitle
      ' 
      lblSubtitle.AutoSize = True
      lblSubtitle.Location = New Point(78, 42)
      lblSubtitle.Margin = New Padding(4, 0, 4, 0)
      lblSubtitle.Name = "lblSubtitle"
      lblSubtitle.Size = New Size(47, 15)
      lblSubtitle.TabIndex = 2
      lblSubtitle.Text = "Subtitle"
      ' 
      ' frmSysPurge
      ' 
      AutoScaleDimensions = New SizeF(7F, 15F)
      AutoScaleMode = AutoScaleMode.Font
      ClientSize = New Size(1213, 738)
      Controls.Add(pnlMainHost)
      Controls.Add(sidebar)
      Icon = CType(resources.GetObject("$this.Icon"), Icon)
      Margin = New Padding(4, 3, 4, 3)
      MinimumSize = New Size(1001, 594)
      Name = "frmSysPurge"
      StartPosition = FormStartPosition.CenterScreen
      Text = "SysPurge"
      sidebar.ResumeLayout(False)
      pnlMainHost.ResumeLayout(False)
      mainPanel.ResumeLayout(False)
      pnlHeader.ResumeLayout(False)
      pnlHeader.PerformLayout()
      ResumeLayout(False)

   End Sub

   Friend WithEvents sidebar As Panel
   Friend WithEvents nav As SideNav
   Friend WithEvents pnlBrand As Panel
   Friend WithEvents pnlStatus As Panel
   Friend WithEvents pnlMainHost As Panel
   Friend WithEvents mainPanel As Panel
   Friend WithEvents host As Panel
   Friend WithEvents pnlHeader As Panel
   Friend WithEvents headerIcon As IconTile
   Friend WithEvents lblTitle As Label
   Friend WithEvents lblSubtitle As Label
End Class
