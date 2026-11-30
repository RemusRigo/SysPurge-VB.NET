'--------------------------------------------------------------------------------------------------
' SysPurge: Theme\GlassCard.vb: frosted-glass card (icon + caption, big value, detail line)
'    © 2026 Remus Rigo
'       v1.0.20261130
'
'    WinForms can't show what is behind a control, so the glass effect is drawn: the brand blue
'    (from the app icon) with a soft glow as the "backdrop", a translucent white layer on top, a hairline light border and a
'    faint highlight along the top edge.
'--------------------------------------------------------------------------------------------------

Imports System.ComponentModel
Imports System.Drawing.Drawing2D

''' <summary>Frosted-glass card: Glyph + Caption on top, a big Value, an optional small Detail line.</summary>
Public Class GlassCard
   Inherits Control

   Private Shared ReadOnly ValueFont As Font = DarkUI.MakeFont("Segoe UI Variable Display Light", "Segoe UI Light", 20.0F)
   Private Shared ReadOnly CaptionFont As Font = DarkUI.MakeFont("Segoe UI Variable Text Semibold", "Segoe UI Semibold", 8.0F)
   Private Shared ReadOnly GlyphFont As New Font(DarkUI.IconFontName, 11.0F)

   Private _glyph As String = ""
   Private _caption As String = ""
   Private _value As String = ""
   Private _detail As String = ""

   Public Sub New()
      SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or
               ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
      BackColor = DarkUI.Sidebar
   End Sub

   <Category("Appearance"), DefaultValue(""), Description("Segoe MDL2 Assets glyph shown before the caption.")>
   Public Property Glyph As String
      Get
         Return _glyph
      End Get
      Set(v As String)
         _glyph = If(v, "") : Invalidate()
      End Set
   End Property

   <Category("Appearance"), DefaultValue(""), Description("Small caption, shown in capitals.")>
   Public Property Caption As String
      Get
         Return _caption
      End Get
      Set(v As String)
         _caption = If(v, "") : Invalidate()
      End Set
   End Property

   <Category("Appearance"), DefaultValue(""), Description("The big value.")>
   Public Property Value As String
      Get
         Return _value
      End Get
      Set(v As String)
         _value = If(v, "") : Invalidate()
      End Set
   End Property

   <Category("Appearance"), DefaultValue(""), Description("Small line under the value.")>
   Public Property Detail As String
      Get
         Return _detail
      End Get
      Set(v As String)
         _detail = If(v, "") : Invalidate()
      End Set
   End Property

   ''' <summary>Height that fits the content at the current DPI.</summary>
   Public Function PreferredCardHeight() As Integer
      Return Px(If(_detail = "", 96, 122))      ' shorter without the Detail line
   End Function

   Private Function Px(v As Single) As Integer
      Return CInt(Math.Round(v * DeviceDpi / 96.0F))
   End Function

   Protected Overrides Sub OnPaint(e As PaintEventArgs)
      Dim g = e.Graphics
      g.Clear(BackColor)
      g.SmoothingMode = SmoothingMode.AntiAlias

      Dim card As New RectangleF(Px(16), Px(8), Width - Px(32) - 1, Height - Px(16) - 1)
      If card.Width <= 0 OrElse card.Height <= 0 Then Return
      Dim radius = Px(12)

      Using shape = DarkUI.RoundedRect(card, radius)
         ' 1. backdrop: the brand blue "behind the glass", deeper in the bottom-right corner
         Using b As New LinearGradientBrush(card, Color.FromArgb(150, DarkUI.Brand), Color.FromArgb(150, DarkUI.BrandDeep), 45.0F)
            g.FillPath(b, shape)
         End Using
         ' soft glow in the top-left, like light through frosted glass
         Using glowPath As New GraphicsPath()
            glowPath.AddEllipse(card.X - card.Width * 0.3F, card.Y - card.Height * 0.6F, card.Width * 1.1F, card.Height * 1.5F)
            Using glow As New PathGradientBrush(glowPath) With {
                     .CenterColor = Color.FromArgb(70, DarkUI.BrandLight),
                     .SurroundColors = {Color.FromArgb(0, DarkUI.BrandLight)}}
               Dim oldClip = g.Clip
               g.SetClip(shape)
               g.FillPath(glow, glowPath)
               g.Clip = oldClip
            End Using
         End Using

         ' 2. the glass: translucent white, brighter at the top
         Using b As New LinearGradientBrush(card, Color.FromArgb(30, Color.White), Color.FromArgb(10, Color.White), 90.0F)
            g.FillPath(b, shape)
         End Using

         ' 3. hairline border, lit from the top-left
         Using b As New LinearGradientBrush(RectangleF.Inflate(card, 1, 1), Color.FromArgb(90, Color.White), Color.FromArgb(25, Color.White), 60.0F),
               pen As New Pen(b, 1.0F)
            g.DrawPath(pen, shape)
         End Using
      End Using

      ' --- content
      Dim left = CInt(card.X) + Px(16)
      Dim top = CInt(card.Y) + Px(14)
      Dim captionColor = DarkUI.Blend(DarkUI.BrandLight, Color.White, 0.55F)
      Dim x = left
      If _glyph <> "" Then
         TextRenderer.DrawText(g, _glyph, GlyphFont, New Point(x, top), DarkUI.Blend(DarkUI.BrandLight, Color.White, 0.35F),
                               TextFormatFlags.NoPadding)
         x += TextRenderer.MeasureText(g, _glyph, GlyphFont, Size.Empty, TextFormatFlags.NoPadding).Width + Px(8)
      End If
      Dim capSize = TextRenderer.MeasureText(g, _caption.ToUpperInvariant(), CaptionFont, Size.Empty, TextFormatFlags.NoPadding)
      TextRenderer.DrawText(g, _caption.ToUpperInvariant(), CaptionFont,
                            New Point(x, top + (TextRenderer.MeasureText(g, "X", GlyphFont, Size.Empty, TextFormatFlags.NoPadding).Height - capSize.Height) \ 2),
                            captionColor, TextFormatFlags.NoPadding)

      Dim valueTop = top + Px(24)
      Dim textWidth = CInt(card.Right) - Px(16) - left
      TextRenderer.DrawText(g, _value, ValueFont, New Rectangle(left - Px(2), valueTop, textWidth + Px(2), Px(40)), Color.White,
                            TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine Or
                            TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPadding)

      If _detail = "" Then Return
      TextRenderer.DrawText(g, _detail, DarkUI.Small, New Rectangle(left, valueTop + Px(44), textWidth, Px(18)),
                            DarkUI.Blend(DarkUI.TextSoft, Color.White, 0.2F),
                            TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine Or
                            TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
   End Sub

End Class
