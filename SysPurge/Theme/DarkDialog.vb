'--------------------------------------------------------------------------------------------------
' SysPurge: Theme\DarkDialog.vb: dark message box with custom button texts
'    © 2026 Remus Rigo
'       v1.0.20261130
'
'    DarkDialog.Ask(owner, title, message, primaryText, secondaryText)
'       primary   (blue)    -> DialogResult.OK
'       secondary (grey)    -> DialogResult.Cancel (also Esc and the window's X); has the focus,
'                              so an accidental Enter/Esc never triggers the primary action
'--------------------------------------------------------------------------------------------------

Public Class DarkDialog
   Inherits Form

   Private Const GlyphWarning As Char = ChrW(&HE7BA)    ' Segoe MDL2 Assets: Warning

   ''' <summary>Shows the dialog centred on owner. OK = primary button, Cancel = secondary / Esc / X.</summary>
   Public Shared Function Ask(owner As IWin32Window, title As String, message As String,
                              primaryText As String, secondaryText As String) As DialogResult
      Using dlg As New DarkDialog(title, message, primaryText, secondaryText)
         Return dlg.ShowDialog(owner)
      End Using
   End Function

   Private Sub New(title As String, message As String, primaryText As String, secondaryText As String)
      Dim s As Single = DeviceDpi / 96.0F                  ' spacing scales with the screen DPI
      Dim px = Function(v As Integer) CInt(Math.Round(v * s))

      Text = appName
      FormBorderStyle = FormBorderStyle.FixedDialog
      MaximizeBox = False
      MinimizeBox = False
      ShowIcon = False
      ShowInTaskbar = False
      StartPosition = FormStartPosition.CenterParent
      BackColor = DarkUI.Main
      Font = DarkUI.Body
      AutoScaleMode = AutoScaleMode.None

      ' --- body: icon, title, message
      Dim icon As New Label With {
         .AutoSize = True, .Text = GlyphWarning, .ForeColor = DarkUI.Warning, .BackColor = DarkUI.Main,
         .Font = New Font(DarkUI.IconFontName, 20.0F), .Location = New Point(px(24), px(26))}

      Dim textLeft = px(24) + px(44)
      Dim lblTitle As New Label With {
         .AutoSize = True, .Text = title, .Font = DarkUI.Title, .ForeColor = DarkUI.Text, .BackColor = DarkUI.Main,
         .Location = New Point(textLeft, px(22))}

      Dim lblMessage As New Label With {
         .AutoSize = True, .Text = message, .Font = DarkUI.Body, .ForeColor = DarkUI.TextSoft, .BackColor = DarkUI.Main,
         .MaximumSize = New Size(px(380), 0), .UseMnemonic = False}

      Controls.AddRange({icon, lblTitle, lblMessage})
      lblMessage.Location = New Point(textLeft, lblTitle.Bottom + px(8))

      ' --- bottom bar: buttons right-aligned, primary first
      Dim bar As New Panel With {.Dock = DockStyle.Bottom, .Height = px(64), .BackColor = DarkUI.Sidebar}
      Dim btnPrimary As New Button With {.Text = primaryText, .Tag = "primary", .DialogResult = DialogResult.OK}
      Dim btnSecondary As New Button With {.Text = secondaryText, .DialogResult = DialogResult.Cancel}
      bar.Controls.AddRange({btnPrimary, btnSecondary})
      Controls.Add(bar)

      For Each b In {btnPrimary, btnSecondary}
         DarkButton.Attach(b)
         b.Size = New Size(Math.Max(px(96), TextRenderer.MeasureText(b.Text, b.Font).Width + px(36)), px(34))
      Next

      ' --- size the dialog to its content, then place the buttons
      Dim contentRight = Math.Max(lblTitle.Right, lblMessage.Right)
      Dim buttonsWidth = btnPrimary.Width + px(8) + btnSecondary.Width
      ClientSize = New Size(Math.Max(contentRight, buttonsWidth + px(24)) + px(24),
                            Math.Max(lblMessage.Bottom, icon.Bottom) + px(24) + bar.Height)

      btnSecondary.Location = New Point(ClientSize.Width - px(24) - btnSecondary.Width, (bar.Height - btnSecondary.Height) \ 2)
      btnPrimary.Location = New Point(btnSecondary.Left - px(8) - btnPrimary.Width, btnSecondary.Top)

      CancelButton = btnSecondary                          ' Esc = secondary
      ActiveControl = btnSecondary                         ' Enter = secondary (the safe choice)
   End Sub

   Protected Overrides Sub OnHandleCreated(e As EventArgs)
      MyBase.OnHandleCreated(e)
      DarkUI.DarkTitleBar(Me, DarkUI.Main)
   End Sub

End Class
