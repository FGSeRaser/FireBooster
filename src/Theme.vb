' Fire Booster – von FGSeRaser (https://github.com/FGSeRaser)
Public Module Theme
    Public ReadOnly Bg As Color = Color.FromArgb(22, 23, 28)
    Public ReadOnly PanelColor As Color = Color.FromArgb(31, 33, 40)
    Public ReadOnly CardColor As Color = Color.FromArgb(40, 43, 52)
    Public ReadOnly InputColor As Color = Color.FromArgb(52, 56, 67)
    Public ReadOnly Fg As Color = Color.FromArgb(234, 236, 242)
    Public ReadOnly Muted As Color = Color.FromArgb(152, 158, 175)
    Public ReadOnly Accent As Color = Color.FromArgb(255, 140, 26)
    Public ReadOnly AccentHover As Color = Color.FromArgb(255, 165, 70)
    Public ReadOnly Good As Color = Color.FromArgb(80, 205, 125)
    Public ReadOnly Bad As Color = Color.FromArgb(240, 95, 95)
    Public ReadOnly Warn As Color = Color.FromArgb(242, 192, 64)

    Public Function UiFont(Optional size As Single = 10.0F, Optional bold As Boolean = False) As Font
        Return New Font("Segoe UI", size, If(bold, FontStyle.Bold, FontStyle.Regular))
    End Function

    Public Function MakeButton(text As String, Optional primary As Boolean = False) As Button
        Dim b As New Button With {
            .Text = text,
            .AutoSize = True,
            .AutoSizeMode = AutoSizeMode.GrowAndShrink,
            .Padding = New Padding(12, 6, 12, 6),
            .Margin = New Padding(0, 6, 10, 0),
            .FlatStyle = FlatStyle.Flat,
            .Font = UiFont(10, primary),
            .Cursor = Cursors.Hand,
            .UseMnemonic = False,
            .BackColor = If(primary, Accent, InputColor),
            .ForeColor = If(primary, Color.FromArgb(25, 20, 10), Fg),
            .UseVisualStyleBackColor = False
        }
        b.FlatAppearance.BorderSize = 0
        b.FlatAppearance.MouseOverBackColor = If(primary, AccentHover, Color.FromArgb(66, 71, 85))
        Return b
    End Function

    Public Function MakeLabel(text As String, Optional size As Single = 10.0F, Optional bold As Boolean = False, Optional color As Color = Nothing) As Label
        Return New Label With {
            .Text = text,
            .AutoSize = True,
            .Font = UiFont(size, bold),
            .ForeColor = If(color.IsEmpty, Fg, color),
            .Margin = New Padding(0, 2, 0, 4),
            .BackColor = Color.Transparent,
            .UseMnemonic = False
        }
    End Function

    Public Function MakeCheck(text As String, Optional isChecked As Boolean = True) As CheckBox
        Return New CheckBox With {
            .Text = text,
            .Checked = isChecked,
            .AutoSize = True,
            .Font = UiFont(10),
            .ForeColor = Fg,
            .Margin = New Padding(0, 4, 0, 2),
            .BackColor = Color.Transparent,
            .UseMnemonic = False
        }
    End Function

    Public Function ButtonRow() As FlowLayoutPanel
        Return New FlowLayoutPanel With {
            .FlowDirection = FlowDirection.LeftToRight,
            .AutoSize = True,
            .AutoSizeMode = AutoSizeMode.GrowAndShrink,
            .WrapContents = True,
            .Margin = New Padding(0, 4, 0, 0),
            .BackColor = Color.Transparent
        }
    End Function

    Public Sub StyleListView(lv As ListView)
        lv.BackColor = CardColor
        lv.ForeColor = Fg
        lv.BorderStyle = BorderStyle.None
        lv.Font = UiFont(9.5F)
        lv.FullRowSelect = True
        lv.View = View.Details
        lv.HideSelection = False
        lv.OwnerDraw = True
        AddHandler lv.DrawColumnHeader,
            Sub(s, e)
                Using br As New SolidBrush(PanelColor)
                    e.Graphics.FillRectangle(br, e.Bounds)
                End Using
                Dim r = Rectangle.Inflate(e.Bounds, -6, 0)
                TextRenderer.DrawText(e.Graphics, e.Header.Text, UiFont(9.5F, True), r, Muted,
                                      TextFormatFlags.VerticalCenter Or TextFormatFlags.Left Or TextFormatFlags.EndEllipsis)
            End Sub
        AddHandler lv.DrawItem, Sub(s, e) e.DrawDefault = True
        AddHandler lv.DrawSubItem, Sub(s, e) e.DrawDefault = True
    End Sub
End Module
