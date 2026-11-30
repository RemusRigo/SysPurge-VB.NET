'--------------------------------------------------------------------------------------------------
' SysPurge: Theme\DarkSkin.vb: restyles a page form at runtime
'    © 2026 Remus Rigo
'       v1.0.20261130
'--------------------------------------------------------------------------------------------------

''' <summary>
''' Restyles a page form at runtime, so the page designers and their code stay simple.
''' Call once, after the page has been shown.
'''
''' Page layout expected from the designer:
'''    ListView              : the cleaner list (moved into a rounded card, fills the page)
'''    Panel, Dock = Bottom  : the action bar (pnlBottom), holding
'''       Label  lblCounter  : becomes "N items · M selected" (or any Label with Tag = "counter")
'''       Button(s)          : drawn as rounded dark buttons, right-aligned in designer order
'''                            (left-to-right by X). btnClean, or any Button with Tag = "primary",
'''                            is the blue pill. The designer's Text is kept.
''' To add a button: drop it into pnlBottom, set its Text, handle its Click. Nothing else.
''' </summary>
Public NotInheritable Class DarkSkin

   Private Sub New()
   End Sub

   Private Const BarHeight As Integer = 54
   Private Const ButtonHeight As Integer = 34
   Private Const ButtonGap As Integer = 8

   ' Strong references: a NativeWindow subclass must stay alive as long as its ListView
   Private Shared ReadOnly Darkeners As New List(Of ListViewDarkener)

   Public Shared Sub ApplyToPage(page As Form)
      page.BackColor = DarkUI.Main
      page.Padding = New Padding(18, 6, 18, 0)

      For Each bar In page.Controls.OfType(Of Panel)().Where(Function(p) p.Dock = DockStyle.Bottom).ToList()
         StyleBar(bar)
      Next

      ' ListView -> inside a rounded card
      For Each lv In page.Controls.OfType(Of ListView)().ToList()
         Dim card As New CardPanel With {.Dock = DockStyle.Fill, .Padding = New Padding(8)}
         page.Controls.Add(card)
         card.BringToFront()                  ' docked last: the bottom bar keeps its space
         lv.Parent = card
         lv.Dock = DockStyle.Fill
         lv.BorderStyle = BorderStyle.None
         lv.BackColor = DarkUI.Card
         lv.ForeColor = DarkUI.Text
         lv.Font = DarkUI.Body
         DarkUI.DarkListView(lv)
         If lv.ContextMenuStrip IsNot Nothing Then lv.ContextMenuStrip.Renderer = New DarkMenuRenderer()
         ' Column headers drawn here (runs after CleanerList's handler, which asks for default drawing)
         If lv.OwnerDraw Then AddHandler lv.DrawColumnHeader, AddressOf DrawHeader
         ' Readable group headings, no column lines in the list body
         Darkeners.Add(New ListViewDarkener(lv))
         AttachCounter(page, lv)
      Next

      page.Invalidate(True)
   End Sub

   ''' <summary>True for the counter label: Tag = "counter", or named lblCounter.</summary>
   Private Shared Function IsCounter(lbl As Label) As Boolean
      Return TagIs(lbl, "counter") OrElse lbl.Name = "lblCounter"
   End Function

   ''' <summary>True for the blue (primary) button: Tag = "primary", or named btnClean (with no other Tag).</summary>
   Friend Shared Function IsPrimary(btn As Button) As Boolean
      Return TagIs(btn, "primary") OrElse (btn.Tag Is Nothing AndAlso btn.Name = "btnClean")
   End Function

   Private Shared Function TagIs(c As Control, value As String) As Boolean
      Return TypeOf c.Tag Is String AndAlso String.Equals(CStr(c.Tag), value, StringComparison.OrdinalIgnoreCase)
   End Function

   ''' <summary>Action bar: counter + hint on the left, buttons on the right.</summary>
   Private Shared Sub StyleBar(bar As Panel)
      bar.BackColor = DarkUI.Main
      bar.Height = BarHeight
      bar.Padding = Padding.Empty

      Dim counter = bar.Controls.OfType(Of Label)().FirstOrDefault(Function(l) IsCounter(l))
      Dim hint As Label = Nothing
      If counter IsNot Nothing Then
         counter.AutoSize = True
         counter.Font = DarkUI.Small
         counter.ForeColor = DarkUI.TextSoft
         counter.BackColor = DarkUI.Main
         counter.Anchor = AnchorStyles.Left
         hint = New Label With {.AutoSize = True, .Font = DarkUI.Small, .ForeColor = DarkUI.TextMuted, .BackColor = DarkUI.Main,
                                .Text = "Right-click the list for Check all / Defaults", .Anchor = AnchorStyles.Left}
         bar.Controls.Add(hint)
      End If

      ' Buttons in designer order (left to right); the layout keeps that order, right-aligned
      Dim buttons = bar.Controls.OfType(Of Button)().OrderBy(Function(b) b.Left).ToList()
      For Each btn In buttons
         DarkButton.Attach(btn)
      Next

      Dim arrange = Sub()
                       Dim x = bar.ClientSize.Width
                       For i = buttons.Count - 1 To 0 Step -1
                          Dim btn = buttons(i)
                          If Not btn.Visible Then Continue For
                          Dim w = Math.Max(96, TextRenderer.MeasureText(btn.Text, btn.Font).Width + 36)
                          x -= w
                          btn.SetBounds(x, (bar.ClientSize.Height - ButtonHeight) \ 2, w, ButtonHeight)
                          x -= ButtonGap
                       Next
                       If counter IsNot Nothing Then
                          counter.Location = New Point(2, (bar.ClientSize.Height - counter.Height) \ 2)
                          hint.Location = New Point(counter.Right + 18, (bar.ClientSize.Height - hint.Height) \ 2)
                          hint.Visible = hint.Right < x - 12   ' hide the hint when the buttons need the room
                       End If
                    End Sub
      AddHandler bar.Resize, Sub() arrange()
      For Each btn In buttons
         AddHandler btn.TextChanged, Sub() arrange()
         AddHandler btn.VisibleChanged, Sub() arrange()
      Next
      If counter IsNot Nothing Then AddHandler counter.SizeChanged, Sub() arrange()
      arrange()
   End Sub

   ''' <summary>Dark column header: muted label, thin dividers.</summary>
   Private Shared Sub DrawHeader(sender As Object, e As DrawListViewColumnHeaderEventArgs)
      e.DrawDefault = False
      Dim g = e.Graphics
      Dim r = e.Bounds
      Using b As New SolidBrush(DarkUI.Card)
         g.FillRectangle(b, r)
      End Using
      TextRenderer.DrawText(g, e.Header.Text, DarkUI.Small, New Rectangle(r.X + 8, r.Y, r.Width - 12, r.Height), DarkUI.TextMuted,
                            TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine Or
                            TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
      Using pen As New Pen(DarkUI.Divider)
         g.DrawLine(pen, r.X, r.Bottom - 1, r.Right, r.Bottom - 1)       ' no column dividers, just the bottom line
      End Using
   End Sub

   ''' <summary>"N items · M selected" in the page's counter label, kept up to date.</summary>
   Private Shared Sub AttachCounter(page As Form, lv As ListView)
      Dim lbl = page.Controls.OfType(Of Panel)().
                     SelectMany(Function(p) p.Controls.OfType(Of Label)()).
                     FirstOrDefault(Function(l) IsCounter(l))
      If lbl Is Nothing Then Return
      Dim update = Sub()
                      Dim n = lv.Items.Count
                      Dim c = lv.CheckedItems.Count
                      lbl.Text = $"{n} {If(n = 1, "item", "items")}  ·  {c} selected"
                   End Sub
      update()
      AddHandler lv.ItemChecked, Sub() update()
   End Sub

End Class
