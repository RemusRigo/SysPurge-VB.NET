<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmMSApps
   Inherits System.Windows.Forms.Form

   'Form overrides dispose to clean up the component list.
   <System.Diagnostics.DebuggerNonUserCode()>
   Protected Overrides Sub Dispose(disposing As Boolean)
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
   <System.Diagnostics.DebuggerStepThrough()>
   Private Sub InitializeComponent()
      Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmMSApps))
      lvMSApps = New SPListView()
      pnlBottom = New Panel()
      lblCounter = New Label()
      btnClean = New Button()
      pnlBottom.SuspendLayout()
      SuspendLayout()
      ' 
      ' lvMSApps
      ' 
      lvMSApps.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right
      lvMSApps.CheckBoxes = True
      lvMSApps.FullRowSelect = True
      lvMSApps.Location = New Point(0, 0)
      lvMSApps.Margin = New Padding(4, 3, 4, 3)
      lvMSApps.Name = "lvMSApps"
      lvMSApps.OwnerDraw = True
      lvMSApps.Size = New Size(807, 328)
      lvMSApps.TabIndex = 0
      lvMSApps.UseCompatibleStateImageBehavior = False
      lvMSApps.View = View.Details
      ' 
      ' pnlBottom
      ' 
      pnlBottom.Controls.Add(lblCounter)
      pnlBottom.Controls.Add(btnClean)
      pnlBottom.Dock = DockStyle.Bottom
      pnlBottom.Location = New Point(0, 333)
      pnlBottom.Name = "pnlBottom"
      pnlBottom.Size = New Size(808, 37)
      pnlBottom.TabIndex = 2
      ' 
      ' lblCounter
      ' 
      lblCounter.AutoSize = True
      lblCounter.Location = New Point(3, 19)
      lblCounter.Name = "lblCounter"
      lblCounter.Size = New Size(116, 15)
      lblCounter.TabIndex = 1
      lblCounter.Text = "N items * M selected"
      ' 
      ' btnClean
      ' 
      btnClean.Location = New Point(694, 11)
      btnClean.Name = "btnClean"
      btnClean.Size = New Size(111, 23)
      btnClean.TabIndex = 0
      btnClean.Text = "Clean selected"
      btnClean.UseVisualStyleBackColor = True
      ' 
      ' frmMSApps
      ' 
      AutoScaleDimensions = New SizeF(7F, 15F)
      AutoScaleMode = AutoScaleMode.Font
      ClientSize = New Size(808, 370)
      Controls.Add(pnlBottom)
      Controls.Add(lvMSApps)
      Icon = CType(resources.GetObject("$this.Icon"), Icon)
      Margin = New Padding(4, 3, 4, 3)
      Name = "frmMSApps"
      Text = "SysPurge"
      pnlBottom.ResumeLayout(False)
      pnlBottom.PerformLayout()
      ResumeLayout(False)

   End Sub

   Friend WithEvents lvMSApps As SPListView
   Friend WithEvents pnlBottom As Panel
   Friend WithEvents lblCounter As Label
   Friend WithEvents btnClean As Button

End Class
