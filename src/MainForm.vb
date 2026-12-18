' Fire Booster – von FGSeRaser (https://github.com/FGSeRaser)
Imports System.Diagnostics
Imports System.IO
Imports System.Text.RegularExpressions

Public Enum PkgState
    Unknown
    NotPresent
    Active
    Disabled
    Removed
    Restricted
End Enum

Partial Public Class MainForm
    Inherits Form

    Private Const GitHubProfile As String = "https://github.com/FGSeRaser"
    Private Const GitHubRepo As String = "https://github.com/FGSeRaser/FireBooster"

    Private ReadOnly adb As New AdbClient()
    Private ReadOnly journal As New Journal()
    Private busy As Boolean
    Private polling As Boolean
    Private lastDeviceSig As String = Nothing
    Private suppressComboEvent As Boolean
    Private currentDevice As DeviceInfo

    ' Paketstatus des aktuellen Tablets
    Private allPkgs As New HashSet(Of String)
    Private installedPkgs As New HashSet(Of String)
    Private disabledPkgs As New HashSet(Of String)
    Private pkgsLoaded As Boolean

    ' Layout
    Private contentHost As Panel
    Private ReadOnly pages As New Dictionary(Of String, Control)
    Private ReadOnly navButtons As New Dictionary(Of String, Button)
    Private ReadOnly wrapLabels As New List(Of Label)
    Private logBox As TextBox
    Private statusLabel As Label
    Private progress As ProgressBar
    Private deviceCombo As ComboBox
    Private refreshButton As Button
    Private WithEvents pollTimer As New System.Windows.Forms.Timer With {.Interval = 3000}

    ' Start
    Private lblDevName As Label
    Private lblDevOs As Label
    Private lblDevStats As Label
    Private txtIp As TextBox

    ' Debloat
    Private lvDebloat As ListView
    Private chkOnlyPresent As CheckBox
    Private chkClearData As CheckBox

    ' Werbung
    Private cmbDns As ComboBox
    Private txtDnsInput As TextBox
    Private lblDnsHint As Label
    Private lblDnsState As Label
    Private ReadOnly tweakChecks As New Dictionary(Of String, CheckBox)
    Private chkLocation As CheckBox

    ' Speed
    Private cmbAnim As ComboBox
    Private lblSpeedStats As Label

    ' Apps
    Private lvApps As ListView
    Private txtFilter As TextBox
    Private chkOnlyAmazon As CheckBox

    Private ReadOnly hardBlocked As String() = {"android", "com.android.systemui", "com.android.settings", "com.android.providers.settings", "com.android.shell", "com.android.packageinstaller", "com.android.phone"}

    Public Sub New()
        Text = "Fire Booster – von FGSeRaser"
        Size = New Size(1200, 800)
        MinimumSize = New Size(980, 640)
        StartPosition = FormStartPosition.CenterScreen
        BackColor = Theme.Bg
        ForeColor = Theme.Fg
        Font = Theme.UiFont(10)
        AutoScaleMode = AutoScaleMode.Dpi
        Try
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath)
        Catch
        End Try
        BuildLayout()
        ShowPage("start")
        UpdateDeviceCard()
    End Sub

    Protected Overrides Async Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        Log("Fire Booster gestartet. Name: FGSeRaser – " & GitHubProfile)
        If Not adb.FindAdb() Then
            Log("ADB wurde nicht gefunden – lade die offiziellen Google Platform-Tools herunter …")
            Await RunBusy("ADB wird geladen …", Function() adb.DownloadPlatformToolsAsync(New Progress(Of String)(AddressOf Log)))
        Else
            Log("ADB gefunden: " & adb.AdbPath)
        End If
        If adb.Available Then
            Try
                Await adb.RunRawAsync("start-server", 20000)
            Catch ex As Exception
                Log("ADB-Server konnte nicht starten: " & ex.Message)
            End Try
            pollTimer.Start()
            Await PollDevicesAsync()
        Else
            Log("Ohne ADB geht es nicht. Prüfe deine Internetverbindung und klicke unter 'Info' auf 'ADB aktualisieren'.")
        End If
        UpdateDeviceCard()
    End Sub

#Region "Layout"

    Private Sub BuildLayout()
        Dim root As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 1, .BackColor = Theme.Bg, .Margin = Padding.Empty}
        root.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 220))
        root.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        root.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        Controls.Add(root)

        ' ── Seitenleiste ──
        Dim side As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.TopDown, .WrapContents = False,
                                              .BackColor = Theme.PanelColor, .Margin = Padding.Empty, .Padding = New Padding(0, 20, 0, 0)}
        Dim logo = Theme.MakeLabel("FIRE BOOSTER", 15, True, Theme.Accent)
        logo.Margin = New Padding(20, 0, 0, 0)
        side.Controls.Add(logo)
        Dim by = Theme.MakeLabel("von FGSeRaser", 9, False, Theme.Muted)
        by.Margin = New Padding(21, 0, 0, 22)
        side.Controls.Add(by)
        For Each item In {("start", "Start"), ("debloat", "Debloat"), ("ads", "Werbeblocker"), ("google", "Google Play"), ("shield", "Fire Shield"), ("speed", "Speed"), ("apps", "Alle Apps"), ("info", "Info")}
            side.Controls.Add(NavButton(item.Item1, item.Item2))
        Next
        root.Controls.Add(side, 0, 0)

        ' ── Rechte Seite ──
        Dim right As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 3, .Margin = Padding.Empty, .BackColor = Theme.Bg}
        right.RowStyles.Add(New RowStyle(SizeType.Absolute, 60))
        right.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        right.RowStyles.Add(New RowStyle(SizeType.Absolute, 170))
        root.Controls.Add(right, 1, 0)

        Dim top As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 4, .RowCount = 1, .Padding = New Padding(20, 12, 20, 6), .Margin = Padding.Empty}
        top.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        top.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 420))
        top.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        top.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        Dim lblTab = Theme.MakeLabel("Tablet:", 10, True)
        lblTab.Anchor = AnchorStyles.Left
        lblTab.Margin = New Padding(0, 6, 8, 0)
        top.Controls.Add(lblTab, 0, 0)
        deviceCombo = New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Dock = DockStyle.Fill, .FlatStyle = FlatStyle.Flat,
                                         .BackColor = Theme.InputColor, .ForeColor = Theme.Fg, .Font = Theme.UiFont(10), .Margin = New Padding(0, 4, 8, 0)}
        AddHandler deviceCombo.SelectedIndexChanged, AddressOf DeviceCombo_Changed
        top.Controls.Add(deviceCombo, 1, 0)
        refreshButton = Theme.MakeButton("Aktualisieren")
        refreshButton.Margin = New Padding(0, 2, 8, 0)
        AddHandler refreshButton.Click, Async Sub(s, e)
                                            lastDeviceSig = Nothing
                                            Await PollDevicesAsync()
                                            If currentDevice IsNot Nothing Then Await RunBusy("Lese Tablet aus …", AddressOf RefreshDeviceAsync)
                                        End Sub
        top.Controls.Add(refreshButton, 2, 0)
        statusLabel = Theme.MakeLabel("Bereit", 10, False, Theme.Muted)
        statusLabel.Anchor = AnchorStyles.Right
        top.Controls.Add(statusLabel, 3, 0)
        right.Controls.Add(top, 0, 0)

        contentHost = New Panel With {.Dock = DockStyle.Fill, .BackColor = Theme.Bg, .Margin = Padding.Empty}
        AddHandler contentHost.Resize, Sub(s, e) UpdateWrapWidths()
        right.Controls.Add(contentHost, 0, 1)

        Dim bottom As New Panel With {.Dock = DockStyle.Fill, .Padding = New Padding(20, 0, 20, 14), .Margin = Padding.Empty}
        logBox = New TextBox With {.Dock = DockStyle.Fill, .Multiline = True, .ReadOnly = True, .ScrollBars = ScrollBars.Vertical,
                                   .BackColor = Theme.PanelColor, .ForeColor = Theme.Fg, .BorderStyle = BorderStyle.None,
                                   .Font = New Font("Consolas", 9.5F)}
        progress = New ProgressBar With {.Dock = DockStyle.Top, .Height = 6, .Style = ProgressBarStyle.Blocks}
        bottom.Controls.Add(logBox)
        bottom.Controls.Add(progress)
        right.Controls.Add(bottom, 0, 2)

        AddPage("start", BuildStartPage())
        AddPage("debloat", BuildDebloatPage())
        AddPage("ads", BuildAdsPage())
        AddPage("google", BuildGooglePage())
        AddPage("shield", BuildShieldPage())
        AddPage("speed", BuildSpeedPage())
        AddPage("apps", BuildAppsPage())
        AddPage("info", BuildInfoPage())
    End Sub

    Private Function NavButton(key As String, text As String) As Button
        Dim b As New Button With {.Text = "     " & text, .Width = 220, .Height = 46, .Margin = Padding.Empty, .FlatStyle = FlatStyle.Flat,
                                  .TextAlign = ContentAlignment.MiddleLeft, .ForeColor = Theme.Fg, .BackColor = Theme.PanelColor,
                                  .Font = Theme.UiFont(10.5F), .Cursor = Cursors.Hand, .UseVisualStyleBackColor = False}
        b.FlatAppearance.BorderSize = 0
        b.FlatAppearance.MouseOverBackColor = Theme.CardColor
        AddHandler b.Click, Sub(s, e) ShowPage(key)
        navButtons(key) = b
        Return b
    End Function

    Private Sub AddPage(key As String, page As Control)
        page.Dock = DockStyle.Fill
        page.Visible = False
        contentHost.Controls.Add(page)
        pages(key) = page
    End Sub

    Private Sub ShowPage(key As String)
        For Each kv In pages
            kv.Value.Visible = (kv.Key = key)
        Next
        For Each kv In navButtons
            Dim active = (kv.Key = key)
            kv.Value.BackColor = If(active, Theme.CardColor, Theme.PanelColor)
            kv.Value.ForeColor = If(active, Theme.Accent, Theme.Fg)
            kv.Value.Font = Theme.UiFont(10.5F, active)
        Next
        If key = "apps" Then UpdateAppsList()
        If key = "debloat" Then UpdateDebloatList()
        If key = "google" Then ScanGappsFolder(False)
    End Sub

    Private Function ScrollPage(ByRef stack As TableLayoutPanel) As Panel
        Dim p As New Panel With {.AutoScroll = True, .Padding = New Padding(20, 8, 20, 12), .BackColor = Theme.Bg}
        stack = New TableLayoutPanel With {.Dock = DockStyle.Top, .AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink,
                                           .ColumnCount = 1, .GrowStyle = TableLayoutPanelGrowStyle.AddRows, .BackColor = Theme.Bg}
        stack.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        p.Controls.Add(stack)
        Return p
    End Function

    Private Function Card(title As String, Optional subtitle As String = Nothing) As FlowLayoutPanel
        Dim c As New FlowLayoutPanel With {.FlowDirection = FlowDirection.TopDown, .WrapContents = False, .AutoSize = True,
                                           .AutoSizeMode = AutoSizeMode.GrowAndShrink, .BackColor = Theme.CardColor,
                                           .Padding = New Padding(18, 14, 18, 16), .Margin = New Padding(0, 0, 0, 12), .Dock = DockStyle.Fill}
        c.Controls.Add(Theme.MakeLabel(title, 13, True))
        If subtitle IsNot Nothing Then c.Controls.Add(WrapLabel(subtitle, Theme.Muted))
        Return c
    End Function

    Private Function WrapLabel(text As String, Optional color As Color = Nothing, Optional size As Single = 10.0F) As Label
        Dim l = Theme.MakeLabel(text, size, False, color)
        l.MaximumSize = New Size(Math.Max(300, contentHost.ClientSize.Width - 100), 0)
        wrapLabels.Add(l)
        Return l
    End Function

    Private Sub UpdateWrapWidths()
        Dim w = Math.Max(300, contentHost.ClientSize.Width - 100)
        For Each l In wrapLabels
            l.MaximumSize = New Size(w, 0)
        Next
    End Sub

    Private Function MakeTextBox(Optional width As Integer = 260) As TextBox
        Return New TextBox With {.Width = width, .BackColor = Theme.InputColor, .ForeColor = Theme.Fg, .BorderStyle = BorderStyle.FixedSingle,
                                 .Font = Theme.UiFont(10.5F), .Margin = New Padding(0, 8, 10, 0)}
    End Function

    Private Function MakeCombo(width As Integer) As ComboBox
        Return New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = width, .FlatStyle = FlatStyle.Flat,
                                  .BackColor = Theme.InputColor, .ForeColor = Theme.Fg, .Font = Theme.UiFont(10), .Margin = New Padding(0, 8, 10, 0)}
    End Function

#End Region

#Region "Seiten"

    Private Function BuildStartPage() As Control
        Dim stack As TableLayoutPanel = Nothing
        Dim page = ScrollPage(stack)

        Dim dev = Card("Dein Tablet")
        lblDevName = Theme.MakeLabel("Kein Tablet verbunden", 17, True, Theme.Accent)
        lblDevOs = Theme.MakeLabel("", 10, False, Theme.Muted)
        lblDevStats = Theme.MakeLabel("", 10)
        dev.Controls.Add(lblDevName)
        dev.Controls.Add(lblDevOs)
        dev.Controls.Add(lblDevStats)
        stack.Controls.Add(dev)

        Dim boost = Card("Turbo-Boost (ein Klick)", "Macht dein Fire-Tablet in einem Rutsch schneller und werbefrei – alles lässt sich mit 'Alles rückgängig' wieder umkehren:")
        For Each t In {"•  Amazon-Werbung, Tracking und Alexa abschalten (nur sichere, empfohlene Pakete)",
                       "•  Sperrbildschirm-Werbung, Werbe-ID und Nutzungsdaten aus",
                       "•  Werbeblocker-DNS für alle Apps aktivieren (Auswahl unter 'Werbeblocker')",
                       "•  Animationen beschleunigen, App-Cache leeren, Hintergrund-Apps beenden"}
            boost.Controls.Add(WrapLabel(t))
        Next
        Dim row = Theme.ButtonRow()
        Dim btnBoost = Theme.MakeButton("Turbo-Boost starten", True)
        AddHandler btnBoost.Click, Async Sub(s, e) Await TurboBoostAsync()
        Dim btnUndo = Theme.MakeButton("Alles rückgängig machen")
        AddHandler btnUndo.Click, Async Sub(s, e) Await UndoAllAsync()
        row.Controls.Add(btnBoost)
        row.Controls.Add(btnUndo)
        boost.Controls.Add(row)
        stack.Controls.Add(boost)

        Dim conn = Card("Tablet verbinden")
        For Each t In {"1.  Am Tablet: Einstellungen › Geräteoptionen › Über das Fire-Tablet › 7× auf 'Seriennummer' tippen.",
                       "2.  Zurück zu Geräteoptionen › Entwickleroptionen › 'ADB aktivieren' bzw. 'USB-Debugging' einschalten.",
                       "3.  Per USB-Kabel anschließen und am Tablet 'USB-Debugging zulassen' (Immer zulassen) bestätigen."}
            conn.Controls.Add(WrapLabel(t))
        Next
        conn.Controls.Add(WrapLabel("Ohne Kabel: einmal per USB verbinden, 'WLAN-ADB einschalten' klicken, dann die IP des Tablets eingeben.", Theme.Muted))
        Dim wrow = Theme.ButtonRow()
        txtIp = MakeTextBox(200)
        txtIp.PlaceholderText = "IP, z. B. 192.168.178.40"
        Dim btnConnect = Theme.MakeButton("Per WLAN verbinden")
        AddHandler btnConnect.Click, Async Sub(s, e) Await ConnectWifiAsync()
        Dim btnTcp = Theme.MakeButton("WLAN-ADB einschalten (USB nötig)")
        AddHandler btnTcp.Click, Async Sub(s, e)
                                     If Not RequireDevice() Then Return
                                     Await RunBusy("Schalte WLAN-ADB ein …", Async Function()
                                                                              Dim r = Await adb.RunAsync("tcpip 5555", 20000)
                                                                              Log(AdbClient.FirstLine(r.All))
                                                                              Dim ip = Await adb.ShellAsync("ip -f inet addr show wlan0", 10000)
                                                                              Dim m = Regex.Match(ip.Output, "inet (\d+\.\d+\.\d+\.\d+)")
                                                                              If m.Success Then
                                                                                  txtIp.Text = m.Groups(1).Value
                                                                                  Log("IP des Tablets: " & m.Groups(1).Value & " – jetzt Kabel ab und 'Per WLAN verbinden' klicken.")
                                                                              End If
                                                                          End Function)
                                 End Sub
        wrow.Controls.Add(txtIp)
        wrow.Controls.Add(btnConnect)
        wrow.Controls.Add(btnTcp)
        conn.Controls.Add(wrow)
        stack.Controls.Add(conn)
        Return page
    End Function

    Private Function BuildDebloatPage() As Control
        Dim layout As New TableLayoutPanel With {.ColumnCount = 1, .RowCount = 3, .Padding = New Padding(20, 8, 20, 12), .BackColor = Theme.Bg}
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        layout.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        layout.RowStyles.Add(New RowStyle(SizeType.AutoSize))

        Dim head = Card("Debloat – Amazon-Ballast abschalten",
                        "Haken setzen und 'Deaktivieren' klicken. Zuerst wird sauber deaktiviert; blockt Fire OS das, wird die App nur für deinen Nutzer entfernt. Sperrt Amazon auch das (neuere Fire OS 8), wird sie 'gezähmt': pausiert, kein Hintergrund, Standby. Alles ist wiederherstellbar. 'Nur Experten' kann Amazon-Konto, Appstore oder Datum/Uhrzeit kaputt machen.")
        chkOnlyPresent = Theme.MakeCheck("Nur Apps anzeigen, die auf dem Tablet sind", True)
        chkOnlyPresent.Margin = New Padding(0, 6, 0, 0)
        AddHandler chkOnlyPresent.CheckedChanged, Sub(s, e) UpdateDebloatList()
        chkClearData = Theme.MakeCheck("App-Daten beim Deaktivieren löschen (mehr Speicher, löscht z. B. heruntergeladene Bücher)", False)
        head.Controls.Add(chkOnlyPresent)
        head.Controls.Add(chkClearData)
        layout.Controls.Add(head, 0, 0)

        lvDebloat = New ListView With {.Dock = DockStyle.Fill, .CheckBoxes = True, .ShowItemToolTips = True, .Margin = New Padding(0, 0, 0, 8)}
        Theme.StyleListView(lvDebloat)
        lvDebloat.Columns.Add("App", 280)
        lvDebloat.Columns.Add("Kategorie", 160)
        lvDebloat.Columns.Add("Stufe", 100)
        lvDebloat.Columns.Add("Status", 130)
        lvDebloat.Columns.Add("Paket", 310)
        layout.Controls.Add(lvDebloat, 0, 1)

        Dim buttons = Theme.ButtonRow()
        Dim bRec = Theme.MakeButton("Empfohlene auswählen")
        AddHandler bRec.Click, Sub(s, e) CheckDebloat(Function(c) c.Risk = Risk.Empfohlen)
        Dim bAds = Theme.MakeButton("Amazon-Werbung auswählen")
        AddHandler bAds.Click, Sub(s, e) CheckDebloat(Function(c) c.Category = Catalog.CatAds)
        Dim bNone = Theme.MakeButton("Keine")
        AddHandler bNone.Click, Sub(s, e) CheckDebloat(Function(c) False)
        Dim bDis = Theme.MakeButton("Ausgewählte deaktivieren", True)
        AddHandler bDis.Click, Async Sub(s, e) Await DebloatSelectedAsync()
        Dim bRes = Theme.MakeButton("Ausgewählte wiederherstellen")
        AddHandler bRes.Click, Async Sub(s, e) Await RestoreSelectedAsync()
        For Each b In {bRec, bAds, bNone, bDis, bRes}
            buttons.Controls.Add(b)
        Next
        layout.Controls.Add(buttons, 0, 2)
        Return layout
    End Function

    Private Function BuildAdsPage() As Control
        Dim stack As TableLayoutPanel = Nothing
        Dim page = ScrollPage(stack)

        Dim amz = Card("Amazon-Werbung komplett blocken",
                       "Ein Klick gegen alle Amazon-Werbung: Spezialangebote auf dem Sperrbildschirm, Appstore-Spotlight, Verkaufsangebote, On Deck und die Werbe-ID werden abgeschaltet, die Amazon-Werbeeinstellungen umgestellt und der Werbeblocker-DNS (unten ausgewählt) blockt zusätzlich die Amazon-Werbeserver.")
        Dim arow = Theme.ButtonRow()
        Dim bAmz = Theme.MakeButton("Amazon-Werbung jetzt blocken", True)
        AddHandler bAmz.Click, Async Sub(s, e) Await BlockAmazonAdsAsync()
        arow.Controls.Add(bAmz)
        amz.Controls.Add(arow)
        stack.Controls.Add(amz)

        Dim dns = Card("Werbeblocker für alle Apps (Private DNS)",
                       "Blockt Werbung und Tracker systemweit – in Spielen, Apps und im Browser. Keine Zusatz-App, kein VPN, läuft nach Neustart weiter und kostet keine Leistung. Ab Fire OS 7.")
        cmbDns = MakeCombo(460)
        For Each o In DnsOptions.All
            cmbDns.Items.Add(o)
        Next
        cmbDns.SelectedIndex = 0
        AddHandler cmbDns.SelectedIndexChanged, Sub(s, e) UpdateDnsInput()
        dns.Controls.Add(cmbDns)
        txtDnsInput = MakeTextBox(300)
        dns.Controls.Add(txtDnsInput)
        lblDnsHint = WrapLabel("", Theme.Muted)
        dns.Controls.Add(lblDnsHint)
        Dim drow = Theme.ButtonRow()
        Dim bOn = Theme.MakeButton("Aktivieren", True)
        AddHandler bOn.Click, Async Sub(s, e)
                                  If Not RequireDevice() OrElse Not RequirePrivateDns() Then Return
                                  Dim host = GetSelectedDnsHost(True)
                                  If host Is Nothing Then Return
                                  Await RunBusy("Setze Werbeblocker-DNS …", Async Function()
                                                                           Await SetDnsCoreAsync(host)
                                                                           Await TestDnsCoreAsync()
                                                                       End Function)
                              End Sub
        Dim bOff = Theme.MakeButton("Ausschalten")
        AddHandler bOff.Click, Async Sub(s, e)
                                   If Not RequireDevice() Then Return
                                   Await RunBusy("Schalte DNS aus …", AddressOf DnsOffCoreAsync)
                               End Sub
        Dim bTest = Theme.MakeButton("Werbeblock testen")
        AddHandler bTest.Click, Async Sub(s, e)
                                    If Not RequireDevice() Then Return
                                    Await RunBusy("Teste Werbeblock …", AddressOf TestDnsCoreAsync)
                                End Sub
        drow.Controls.Add(bOn)
        drow.Controls.Add(bOff)
        drow.Controls.Add(bTest)
        dns.Controls.Add(drow)
        lblDnsState = Theme.MakeLabel("Status: –", 10, True, Theme.Muted)
        lblDnsState.Margin = New Padding(0, 10, 0, 0)
        dns.Controls.Add(lblDnsState)
        stack.Controls.Add(dns)
        UpdateDnsInput()

        Dim tw = Card("Amazon-Einstellungen für Werbung & Tracking", "Nur angehakte Punkte werden geändert. Der alte Wert wird gespeichert und kann zurückgeholt werden.")
        For Each t In Tweaks.AdTweaks
            Dim c = Theme.MakeCheck(t.Title, True)
            tweakChecks(t.Id) = c
            tw.Controls.Add(c)
            Dim d = WrapLabel("      " & t.Description, Theme.Muted, 9)
            tw.Controls.Add(d)
        Next
        chkLocation = Theme.MakeCheck(Tweaks.LocationTweak.Title, False)
        tw.Controls.Add(chkLocation)
        tw.Controls.Add(WrapLabel("      " & Tweaks.LocationTweak.Description, Theme.Muted, 9))
        Dim trow = Theme.ButtonRow()
        Dim bApply = Theme.MakeButton("Anwenden", True)
        AddHandler bApply.Click, Async Sub(s, e)
                                     If Not RequireDevice() Then Return
                                     Dim list = Tweaks.AdTweaks.Where(Function(t) tweakChecks(t.Id).Checked).ToList()
                                     If chkLocation.Checked Then list.Add(Tweaks.LocationTweak)
                                     If list.Count = 0 Then Log("Nichts angehakt.") : Return
                                     Await RunBusy("Ändere Einstellungen …", Function() ApplyTweaksCoreAsync(list))
                                 End Sub
        trow.Controls.Add(bApply)
        tw.Controls.Add(trow)
        stack.Controls.Add(tw)

        Dim note = Card("Gut zu wissen")
        note.Controls.Add(WrapLabel("•  Die Empfehlungs-Reihen im Amazon-Startbildschirm ('Für dich', 'Weiterlesen') gehören zum Fire Launcher selbst. Ganz weg sind sie nur mit einem anderen Launcher – APK unter 'Alle Apps' installieren.", Theme.Muted))
        note.Controls.Add(WrapLabel("•  Auf neueren Fire-OS-Versionen sperrt Amazon das Abschalten einzelner System-Apps. Fire Booster versucht dann automatisch den zweiten Weg und zeigt im Protokoll, was nicht ging. Der DNS-Werbeblocker funktioniert trotzdem immer.", Theme.Muted))
        note.Controls.Add(WrapLabel("•  Sperrbildschirm-Werbung auf ganz neuen Fire-OS-Versionen: Lässt sich die App 'Spezialangebote' nicht mehr abschalten, kannst du die Werbung offiziell in deinem Amazon-Konto entfernen (Inhalte und Geräte › Geräte › dein Tablet › Spezialangebote › entfernen, einmalige Gebühr).", Theme.Muted))
        note.Controls.Add(WrapLabel("•  Ist der gewählte DNS-Server nicht erreichbar, hat das Tablet kein Internet. Dann einfach 'Ausschalten' klicken.", Theme.Muted))
        stack.Controls.Add(note)
        Return page
    End Function

    Private Function BuildSpeedPage() As Control
        Dim stack As TableLayoutPanel = Nothing
        Dim page = ScrollPage(stack)

        Dim st = Card("Speicher & Arbeitsspeicher")
        lblSpeedStats = Theme.MakeLabel("–", 11, True)
        st.Controls.Add(lblSpeedStats)
        Dim srow = Theme.ButtonRow()
        Dim bCache = Theme.MakeButton("Cache aller Apps leeren")
        AddHandler bCache.Click, Async Sub(s, e)
                                     If Not RequireDevice() Then Return
                                     Await RunBusy("Leere Cache …", Async Function()
                                                                      Dim before = Await ReadStatsAsync()
                                                                      Await adb.ShellAsync("pm trim-caches 999G", 300000)
                                                                      Dim after = Await ReadStatsAsync()
                                                                      Log($"Cache geleert. Freier Speicher vorher: {before.DataFree} → jetzt: {after.DataFree}")
                                                                      UpdateStatsLabels(after)
                                                                  End Function)
                                 End Sub
        Dim bKill = Theme.MakeButton("Hintergrund-Apps beenden")
        AddHandler bKill.Click, Async Sub(s, e)
                                    If Not RequireDevice() Then Return
                                    Await RunBusy("Beende Hintergrund-Apps …", Async Function()
                                                                                  Dim before = Await ReadStatsAsync()
                                                                                  Await adb.ShellAsync("am kill-all", 30000)
                                                                                  Await Task.Delay(1500)
                                                                                  Dim after = Await ReadStatsAsync()
                                                                                  Log($"Hintergrund-Apps beendet. Freier RAM vorher: {before.RamFree} → jetzt: {after.RamFree}")
                                                                                  UpdateStatsLabels(after)
                                                                              End Function)
                                End Sub
        srow.Controls.Add(bCache)
        srow.Controls.Add(bKill)
        st.Controls.Add(srow)
        stack.Controls.Add(st)

        Dim an = Card("Animationen", "Kürzere Animationen lassen das Tablet sofort flotter wirken.")
        cmbAnim = MakeCombo(260)
        cmbAnim.Items.AddRange(New Object() {"Schnell (0,5×) – empfohlen", "Aus (0×) – am schnellsten", "Normal (1×)"})
        cmbAnim.SelectedIndex = 0
        an.Controls.Add(cmbAnim)
        Dim arow = Theme.ButtonRow()
        Dim bAnim = Theme.MakeButton("Anwenden", True)
        AddHandler bAnim.Click, Async Sub(s, e)
                                    If Not RequireDevice() Then Return
                                    Dim v = {"0.5", "0", "1"}(cmbAnim.SelectedIndex)
                                    Await RunBusy("Setze Animationen …", Function() SetAnimationsCoreAsync(v))
                                End Sub
        arow.Controls.Add(bAnim)
        an.Controls.Add(arow)
        stack.Controls.Add(an)

        Dim opt = Card("Apps optimieren", "Kompiliert alle Apps neu (wie nach einem Update über Nacht). Dauert 5–20 Minuten, danach starten Apps spürbar schneller. Tablet dabei am Kabel lassen.")
        Dim orow = Theme.ButtonRow()
        Dim bOpt = Theme.MakeButton("Apps jetzt optimieren")
        AddHandler bOpt.Click, Async Sub(s, e)
                                   If Not RequireDevice() Then Return
                                   Await RunBusy("Optimiere Apps (kann dauern) …", Async Function()
                                                                                    Log("Starte Optimierung … bitte warten.")
                                                                                    Dim r = Await adb.ShellAsync("cmd package bg-dexopt-job", 40 * 60000)
                                                                                    If r.TimedOut Then
                                                                                        Log("Optimierung läuft länger als 40 Minuten – sie läuft auf dem Tablet weiter.")
                                                                                    Else
                                                                                        Log("Optimierung fertig: " & AdbClient.FirstLine(r.All))
                                                                                    End If
                                                                                End Function)
                               End Sub
        orow.Controls.Add(bOpt)
        opt.Controls.Add(orow)
        stack.Controls.Add(opt)

        Dim ota = Card("Fire-OS-Updates", "Amazon-Updates schließen oft die Lücken, mit denen Tools wie dieses arbeiten, und bringen Werbung zurück. Neuere Fire-OS-Versionen blocken das Sperren aber meistens. Achtung: Ohne Updates fehlen Sicherheits-Updates.")
        Dim urow = Theme.ButtonRow()
        Dim bOtaOff = Theme.MakeButton("Updates sperren")
        AddHandler bOtaOff.Click, Async Sub(s, e)
                                      If Not RequireDevice() Then Return
                                      If MessageBox.Show(Me, "Fire-OS-Updates wirklich sperren? Sicherheits-Updates kommen dann nicht mehr.", "Updates sperren", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) <> DialogResult.Yes Then Return
                                      Await RunBusy("Sperre Updates …", Async Function()
                                                                          Await RefreshPackagesAsync()
                                                                          Dim list = Catalog.OtaPackages.Where(Function(p) StateOf(p) = PkgState.Active).ToList()
                                                                          If list.Count = 0 Then Log("Keine aktiven Update-Pakete gefunden (schon gesperrt oder nicht vorhanden).") : Return
                                                                          Await DisablePackagesCoreAsync(list, False)
                                                                      End Function)
                                  End Sub
        Dim bOtaOn = Theme.MakeButton("Updates wieder erlauben")
        AddHandler bOtaOn.Click, Async Sub(s, e)
                                     If Not RequireDevice() Then Return
                                     Await RunBusy("Erlaube Updates …", Async Function()
                                                                          Await RefreshPackagesAsync()
                                                                          Dim list = Catalog.OtaPackages.Where(Function(p) StateOf(p) = PkgState.Disabled OrElse StateOf(p) = PkgState.Removed OrElse StateOf(p) = PkgState.Restricted).ToList()
                                                                          Await RestorePackagesCoreAsync(list)
                                                                      End Function)
                                 End Sub
        urow.Controls.Add(bOtaOff)
        urow.Controls.Add(bOtaOn)
        ota.Controls.Add(urow)
        stack.Controls.Add(ota)

        Dim rb = Card("Neustart", "Nach dem Debloat einmal neu starten – dann läuft alles frisch.")
        Dim rrow = Theme.ButtonRow()
        Dim bReboot = Theme.MakeButton("Tablet neu starten")
        AddHandler bReboot.Click, Async Sub(s, e)
                                      If Not RequireDevice() Then Return
                                      Await RunBusy("Starte neu …", Async Function()
                                                                       Await adb.RunAsync("reboot", 20000)
                                                                       Log("Tablet startet neu.")
                                                                   End Function)
                                  End Sub
        rrow.Controls.Add(bReboot)
        rb.Controls.Add(rrow)
        stack.Controls.Add(rb)
        Return page
    End Function

    Private Function BuildAppsPage() As Control
        Dim layout As New TableLayoutPanel With {.ColumnCount = 1, .RowCount = 3, .Padding = New Padding(20, 8, 20, 12), .BackColor = Theme.Bg}
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        layout.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        layout.RowStyles.Add(New RowStyle(SizeType.AutoSize))

        Dim head = Card("Alle Apps auf dem Tablet", "Jede App einzeln abschalten oder zurückholen, APKs installieren (z. B. einen anderen Launcher).")
        Dim frow = Theme.ButtonRow()
        txtFilter = MakeTextBox(320)
        txtFilter.PlaceholderText = "Suchen …"
        AddHandler txtFilter.TextChanged, Sub(s, e) UpdateAppsList()
        chkOnlyAmazon = Theme.MakeCheck("Nur Amazon-Apps", False)
        chkOnlyAmazon.Margin = New Padding(0, 10, 0, 0)
        AddHandler chkOnlyAmazon.CheckedChanged, Sub(s, e) UpdateAppsList()
        frow.Controls.Add(txtFilter)
        frow.Controls.Add(chkOnlyAmazon)
        head.Controls.Add(frow)
        layout.Controls.Add(head, 0, 0)

        lvApps = New ListView With {.Dock = DockStyle.Fill, .MultiSelect = True, .Margin = New Padding(0, 0, 0, 8)}
        Theme.StyleListView(lvApps)
        lvApps.Columns.Add("Paket", 380)
        lvApps.Columns.Add("Bekannt als", 300)
        lvApps.Columns.Add("Status", 160)
        layout.Controls.Add(lvApps, 0, 1)

        Dim buttons = Theme.ButtonRow()
        Dim bDis = Theme.MakeButton("Markierte deaktivieren", True)
        AddHandler bDis.Click, Async Sub(s, e) Await AppsDisableAsync()
        Dim bEn = Theme.MakeButton("Markierte wiederherstellen")
        AddHandler bEn.Click, Async Sub(s, e)
                                  If Not RequireDevice() Then Return
                                  Dim sel = lvApps.SelectedItems.Cast(Of ListViewItem)().Select(Function(i) i.Text).ToList()
                                  If sel.Count = 0 Then Log("Keine App markiert.") : Return
                                  Await RunBusy("Stelle Apps wieder her …", Function() RestorePackagesCoreAsync(sel))
                              End Sub
        Dim bApk = Theme.MakeButton("APK installieren …")
        AddHandler bApk.Click, Async Sub(s, e) Await InstallApksAsync()
        Dim bRef = Theme.MakeButton("Liste neu laden")
        AddHandler bRef.Click, Async Sub(s, e)
                                   If Not RequireDevice() Then Return
                                   Await RunBusy("Lese Apps …", AddressOf RefreshPackagesAsync)
                               End Sub
        For Each b In {bDis, bEn, bApk, bRef}
            buttons.Controls.Add(b)
        Next
        layout.Controls.Add(buttons, 0, 2)
        Return layout
    End Function

    Private Function BuildInfoPage() As Control
        Dim stack As TableLayoutPanel = Nothing
        Dim page = ScrollPage(stack)
        Dim ver = Reflection.Assembly.GetExecutingAssembly().GetName().Version
        Dim about = Card("Fire Booster " & $"{ver.Major}.{ver.Minor}.{ver.Build}")
        about.Controls.Add(WrapLabel("Debloat, Werbeblocker und Speed-Boost für Amazon-Fire-Tablets. Kein Root nötig, alles umkehrbar."))
        about.Controls.Add(Theme.MakeLabel("Entwickelt von FGSeRaser", 11, True, Theme.Accent))
        Dim link As New LinkLabel With {.Text = GitHubProfile, .AutoSize = True, .LinkColor = Theme.Accent, .ActiveLinkColor = Theme.AccentHover,
                                        .Font = Theme.UiFont(10.5F), .Margin = New Padding(0, 2, 0, 2)}
        AddHandler link.LinkClicked, Sub(s, e) OpenUrl(GitHubProfile)
        about.Controls.Add(link)
        Dim link2 As New LinkLabel With {.Text = GitHubRepo, .AutoSize = True, .LinkColor = Theme.Accent, .ActiveLinkColor = Theme.AccentHover,
                                         .Font = Theme.UiFont(10.5F), .Margin = New Padding(0, 2, 0, 8)}
        AddHandler link2.LinkClicked, Sub(s, e) OpenUrl(GitHubRepo)
        about.Controls.Add(link2)
        about.Controls.Add(WrapLabel("Danke an: Fire-Tools von mrhaydendp (MIT) – Grundlage der Paketliste. ADB stammt aus den offiziellen Google Platform-Tools.", Theme.Muted, 9))
        stack.Controls.Add(about)

        Dim tools = Card("Werkzeuge")
        Dim row = Theme.ButtonRow()
        Dim bAdb = Theme.MakeButton("ADB aktualisieren")
        AddHandler bAdb.Click, Async Sub(s, e)
                                   pollTimer.Stop()
                                   Await RunBusy("Aktualisiere ADB …", Function() adb.DownloadPlatformToolsAsync(New Progress(Of String)(AddressOf Log)))
                                   If adb.Available Then pollTimer.Start()
                               End Sub
        Dim bData = Theme.MakeButton("Daten-Ordner öffnen")
        AddHandler bData.Click, Sub(s, e)
                                    Directory.CreateDirectory(Journal.DataDir)
                                    OpenUrl(Journal.DataDir)
                                End Sub
        Dim bLog = Theme.MakeButton("Protokoll speichern")
        AddHandler bLog.Click, Sub(s, e)
                                   Directory.CreateDirectory(Journal.DataDir)
                                   Dim f = Path.Combine(Journal.DataDir, $"protokoll_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.txt")
                                   File.WriteAllText(f, logBox.Text)
                                   Log("Protokoll gespeichert: " & f)
                               End Sub
        row.Controls.Add(bAdb)
        row.Controls.Add(bData)
        row.Controls.Add(bLog)
        tools.Controls.Add(row)
        stack.Controls.Add(tools)
        Return page
    End Function

#End Region

#Region "Gerät"

    Private Async Sub PollTimer_Tick(sender As Object, e As EventArgs) Handles pollTimer.Tick
        Await PollDevicesAsync()
    End Sub

    Private Async Function PollDevicesAsync() As Task
        If polling OrElse busy OrElse Not adb.Available Then Return
        polling = True
        Try
            Dim list = Await adb.ListDevicesAsync()
            Dim sig = String.Join("|", list.Select(Function(d) d.Serial & ":" & d.State))
            If sig = lastDeviceSig Then Return
            lastDeviceSig = sig
            For Each d In list.Where(Function(x) x.State = "device")
                Try
                    Await adb.LoadDeviceDetailsAsync(d)
                Catch
                End Try
            Next
            Dim prevSerial = If(currentDevice IsNot Nothing, currentDevice.Serial, "")
            suppressComboEvent = True
            deviceCombo.Items.Clear()
            For Each d In list
                deviceCombo.Items.Add(d)
            Next
            Dim idx = list.FindIndex(Function(d) d.Serial = prevSerial)
            If idx < 0 AndAlso list.Count > 0 Then idx = Math.Max(0, list.FindIndex(Function(d) d.State = "device"))
            If idx >= 0 Then deviceCombo.SelectedIndex = idx
            suppressComboEvent = False
            If list.Count = 0 Then
                If currentDevice IsNot Nothing Then Log("Tablet getrennt.")
                currentDevice = Nothing
                adb.Serial = ""
                pkgsLoaded = False
                UpdateDeviceCard()
                UpdateDebloatList()
            Else
                Await SelectDeviceAsync(list(idx))
            End If
        Catch ex As Exception
            Log("Geräte-Suche: " & ex.Message)
        Finally
            polling = False
            suppressComboEvent = False
        End Try
    End Function

    Private Async Sub DeviceCombo_Changed(sender As Object, e As EventArgs)
        If suppressComboEvent Then Return
        Dim d = TryCast(deviceCombo.SelectedItem, DeviceInfo)
        If d IsNot Nothing Then Await SelectDeviceAsync(d)
    End Sub

    Private Async Function SelectDeviceAsync(d As DeviceInfo) As Task
        adb.Serial = d.Serial
        If d.State <> "device" Then
            currentDevice = Nothing
            pkgsLoaded = False
            UpdateDeviceCard(d)
            If d.State = "unauthorized" Then Log("Bitte am Tablet 'USB-Debugging zulassen' bestätigen (Haken bei 'Immer zulassen').")
            Return
        End If
        Dim changed = currentDevice Is Nothing OrElse currentDevice.Serial <> d.Serial
        currentDevice = d
        journal.ForDevice(d.Key, d.DisplayName)
        UpdateDeviceCard()
        If changed Then
            Log($"Verbunden: {d.DisplayName} – {If(d.FireOS <> "", d.FireOS, "Android")} (SDK {d.Sdk})")
            If Not d.IsFire Then Log("Hinweis: Das ist kein Amazon-Fire-Gerät. Debloat-Liste und Amazon-Funktionen passen dann nicht.")
            Await RunBusy("Lese Tablet aus …", AddressOf RefreshDeviceAsync)
        End If
    End Function

    Private Async Function RefreshDeviceAsync() As Task
        If currentDevice Is Nothing Then Return
        Dim stats = Await ReadStatsAsync()
        UpdateStatsLabels(stats)
        Await ReadDnsStateAsync()
        Await RefreshPackagesAsync()
        Await RefreshGoogleStatusAsync()
        Await RefreshShieldStatusAsync()
    End Function

    Private Sub UpdateDeviceCard(Optional pending As DeviceInfo = Nothing)
        If currentDevice Is Nothing Then
            If pending IsNot Nothing AndAlso pending.State = "unauthorized" Then
                lblDevName.Text = "Tablet gefunden – bitte am Tablet erlauben"
                lblDevOs.Text = "Auf dem Tablet erscheint 'USB-Debugging zulassen?' → Immer zulassen → OK."
            ElseIf pending IsNot Nothing Then
                lblDevName.Text = "Tablet: " & pending.State
                lblDevOs.Text = "Kabel neu einstecken oder ADB am Tablet aus- und wieder einschalten."
            Else
                lblDevName.Text = "Kein Tablet verbunden"
                lblDevOs.Text = If(adb.Available, "Schließe dein Fire-Tablet per USB an (Anleitung unten).", "ADB fehlt – unter 'Info' auf 'ADB aktualisieren' klicken.")
            End If
            lblDevStats.Text = ""
            Return
        End If
        lblDevName.Text = currentDevice.DisplayName
        lblDevOs.Text = $"{If(currentDevice.FireOS <> "", currentDevice.FireOS, "Kein Fire OS erkannt")}   •   Android-SDK {currentDevice.Sdk}   •   Modell {currentDevice.Model}"
    End Sub

    Private Class Stats
        Public RamFree As String = "?"
        Public RamTotal As String = "?"
        Public DataFree As String = "?"
        Public DataTotal As String = "?"
    End Class

    Private Async Function ReadStatsAsync() As Task(Of Stats)
        Dim s As New Stats()
        Try
            Dim r = Await adb.ShellAsync("cat /proc/meminfo; df /data", 15000)
            Dim mTotal = Regex.Match(r.Output, "MemTotal:\s+(\d+)")
            Dim mAvail = Regex.Match(r.Output, "MemAvailable:\s+(\d+)")
            If mTotal.Success Then s.RamTotal = FormatKb(CLng(mTotal.Groups(1).Value))
            If mAvail.Success Then s.RamFree = FormatKb(CLng(mAvail.Groups(1).Value))
            For Each line In r.Output.Split(Chars.Lf)
                Dim t = line.Trim()
                If t.EndsWith("/data") Then
                    Dim parts = t.Split({" "c}, StringSplitOptions.RemoveEmptyEntries)
                    Dim total, avail As Long
                    If parts.Length >= 4 AndAlso Long.TryParse(parts(1), total) AndAlso Long.TryParse(parts(3), avail) Then
                        s.DataTotal = FormatKb(total)
                        s.DataFree = FormatKb(avail)
                    End If
                End If
            Next
        Catch ex As Exception
            Log("Konnte Speicher nicht lesen: " & ex.Message)
        End Try
        Return s
    End Function

    Private Shared Function FormatKb(kb As Long) As String
        If kb >= 1024L * 1024L Then Return (kb / 1024.0 / 1024.0).ToString("0.0") & " GB"
        Return (kb / 1024.0).ToString("0") & " MB"
    End Function

    Private Sub UpdateStatsLabels(s As Stats)
        Dim text = $"Arbeitsspeicher frei: {s.RamFree} von {s.RamTotal}      Speicher frei: {s.DataFree} von {s.DataTotal}"
        lblDevStats.Text = text
        lblSpeedStats.Text = text
    End Sub

    Private Async Function ConnectWifiAsync() As Task
        Dim ip = txtIp.Text.Trim()
        If Not Regex.IsMatch(ip, "^\d{1,3}(\.\d{1,3}){3}(:\d{1,5})?$") Then
            MessageBox.Show(Me, "Bitte eine gültige IP eingeben, z. B. 192.168.178.40", "WLAN", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If
        If Not ip.Contains(":") Then ip &= ":5555"
        Await RunBusy("Verbinde per WLAN …", Async Function()
                                                Dim r = Await adb.RunRawAsync("connect " & ip, 20000)
                                                Log(AdbClient.FirstLine(r.All))
                                            End Function)
        lastDeviceSig = Nothing
        Await PollDevicesAsync()
    End Function

#End Region

#Region "Pakete"

    Private Async Function RefreshPackagesAsync() As Task
        If currentDevice Is Nothing Then Return
        installedPkgs = AdbClient.ParsePackages((Await adb.ShellAsync("pm list packages --user 0", 60000)).Output)
        disabledPkgs = AdbClient.ParsePackages((Await adb.ShellAsync("pm list packages -d --user 0", 60000)).Output)
        allPkgs = AdbClient.ParsePackages((Await adb.ShellAsync("pm list packages -u --user 0", 60000)).Output)
        allPkgs.UnionWith(installedPkgs)
        pkgsLoaded = installedPkgs.Count > 0
        UpdateDebloatList()
        UpdateAppsList()
    End Function

    Private Function StateOf(pkg As String) As PkgState
        If Not pkgsLoaded Then Return PkgState.Unknown
        If installedPkgs.Contains(pkg) Then
            If disabledPkgs.Contains(pkg) Then Return PkgState.Disabled
            If currentDevice IsNot Nothing AndAlso journal.ActionOf(currentDevice.Key, pkg) = "restricted" Then Return PkgState.Restricted
            Return PkgState.Active
        End If
        If allPkgs.Contains(pkg) Then Return PkgState.Removed
        Return PkgState.NotPresent
    End Function

    Private Shared Function StateText(s As PkgState) As String
        Select Case s
            Case PkgState.Active : Return "Aktiv"
            Case PkgState.Disabled : Return "Deaktiviert"
            Case PkgState.Removed : Return "Entfernt (Nutzer)"
            Case PkgState.Restricted : Return "Gezähmt"
            Case PkgState.NotPresent : Return "Nicht vorhanden"
            Case Else : Return "–"
        End Select
    End Function

    Private Shared Function StateColor(s As PkgState) As Color
        Select Case s
            Case PkgState.Active : Return Theme.Warn
            Case PkgState.Disabled, PkgState.Removed : Return Theme.Good
            Case PkgState.Restricted : Return Theme.Accent
            Case Else : Return Theme.Muted
        End Select
    End Function

    Private Sub UpdateDebloatList()
        If lvDebloat Is Nothing Then Return
        Dim checkedPkgs = lvDebloat.CheckedItems.Cast(Of ListViewItem)().Select(Function(i) DirectCast(i.Tag, CatalogEntry).Package).ToHashSet()
        lvDebloat.BeginUpdate()
        lvDebloat.Items.Clear()
        For Each cat In Catalog.CategoryOrder
            For Each c In Catalog.ByCategory(cat)
                Dim st = StateOf(c.Package)
                If chkOnlyPresent.Checked AndAlso pkgsLoaded AndAlso st = PkgState.NotPresent Then Continue For
                Dim it As New ListViewItem(c.Name) With {.Tag = c, .ToolTipText = c.Description, .UseItemStyleForSubItems = False, .Checked = checkedPkgs.Contains(c.Package)}
                it.SubItems.Add(c.Category)
                Dim riskItem = it.SubItems.Add(c.RiskText)
                riskItem.ForeColor = If(c.Risk = Risk.Experte, Theme.Bad, If(c.Risk = Risk.Empfohlen, Theme.Accent, Theme.Muted))
                Dim stItem = it.SubItems.Add(StateText(st))
                stItem.ForeColor = StateColor(st)
                Dim pkgItem = it.SubItems.Add(c.Package)
                pkgItem.ForeColor = Theme.Muted
                For Each si As ListViewItem.ListViewSubItem In it.SubItems
                    si.BackColor = Theme.CardColor
                Next
                lvDebloat.Items.Add(it)
            Next
        Next
        lvDebloat.EndUpdate()
    End Sub

    Private Sub CheckDebloat(predicate As Func(Of CatalogEntry, Boolean))
        For Each it As ListViewItem In lvDebloat.Items
            it.Checked = predicate(DirectCast(it.Tag, CatalogEntry))
        Next
    End Sub

    Private Sub UpdateAppsList()
        If lvApps Is Nothing OrElse Not pages.ContainsKey("apps") OrElse Not pages("apps").Visible Then Return
        Dim filter = txtFilter.Text.Trim().ToLowerInvariant()
        lvApps.BeginUpdate()
        lvApps.Items.Clear()
        For Each pkg In allPkgs.OrderBy(Function(p) p)
            If chkOnlyAmazon.Checked AndAlso Not (pkg.Contains("amazon") OrElse pkg.Contains("fireos") OrElse pkg.Contains("kindle")) Then Continue For
            Dim entry = Catalog.Find(pkg)
            Dim known = If(entry IsNot Nothing, entry.Name, "")
            If filter <> "" AndAlso Not pkg.ToLowerInvariant().Contains(filter) AndAlso Not known.ToLowerInvariant().Contains(filter) Then Continue For
            Dim st = StateOf(pkg)
            Dim it As New ListViewItem(pkg) With {.UseItemStyleForSubItems = False}
            it.SubItems.Add(known)
            Dim si = it.SubItems.Add(StateText(st))
            si.ForeColor = If(st = PkgState.Active, Theme.Fg, If(st = PkgState.Restricted, Theme.Accent, Theme.Good))
            For Each sub1 As ListViewItem.ListViewSubItem In it.SubItems
                sub1.BackColor = Theme.CardColor
            Next
            lvApps.Items.Add(it)
        Next
        lvApps.EndUpdate()
    End Sub

    ''' <summary>Deaktiviert Pakete. Stufe 2: für Nutzer entfernen. Stufe 3 (wenn Fire OS beides sperrt): App zähmen.</summary>
    Private Async Function DisablePackagesCoreAsync(pkgs As List(Of String), clearData As Boolean) As Task(Of (Ok As Integer, Tamed As Integer, Failed As Integer))
        Dim ok = 0, tamed = 0, failed = 0, i = 0
        SetProgress(0, pkgs.Count)
        For Each pkg In pkgs
            i += 1
            Dim r = Await adb.ShellAsync("pm disable-user --user 0 " & pkg, 30000)
            If r.All.Contains("new state: disabled") Then
                journal.AddPackage(currentDevice.Key, pkg, "disabled")
                If clearData Then Await adb.ShellAsync("pm clear --user 0 " & pkg, 30000)
                Log($"✔ deaktiviert: {PkgLabel(pkg)}")
                ok += 1
            Else
                Dim r2 = Await adb.ShellAsync("pm uninstall -k --user 0 " & pkg, 30000)
                If r2.All.Contains("Success") Then
                    journal.AddPackage(currentDevice.Key, pkg, "removed")
                    Log($"✔ für Nutzer entfernt: {PkgLabel(pkg)}")
                    ok += 1
                Else
                    Dim how = Await TamePackageAsync(pkg)
                    If how <> "" Then
                        journal.AddPackage(currentDevice.Key, pkg, "restricted")
                        Log($"◐ gezähmt: {PkgLabel(pkg)} – {how}")
                        tamed += 1
                    Else
                        Log($"✖ blockiert: {PkgLabel(pkg)} – {ErrorText(r.All)}")
                        failed += 1
                    End If
                End If
            End If
            SetProgress(i, pkgs.Count)
        Next
        Await RefreshPackagesAsync()
        Log($"Fertig: {ok} abgeschaltet, {tamed} gezähmt, {failed} komplett blockiert.")
        If tamed > 0 Then
            Log("Gezähmt = Amazon sperrt auf deinem Fire OS das Abschalten. Die App bleibt sichtbar, darf aber nicht mehr im Hintergrund laufen, ist pausiert und im Standby. Werbe- und Tracking-Server blockt zusätzlich der Werbeblocker-DNS. Noch stärker: Bereich 'Fire Shield' nimmt diesen Apps komplett das Internet.")
        End If
        Return (ok, tamed, failed)
    End Function

    ''' <summary>Stufe 3 ohne Root: pausieren, Hintergrund verbieten, Standby. Gibt zurück, was geklappt hat ("" = nichts).</summary>
    Private Async Function TamePackageAsync(pkg As String) As Task(Of String)
        Dim done As New List(Of String)
        Await adb.ShellAsync("am force-stop " & pkg, 15000)
        Dim s1 = Await adb.ShellAsync("pm suspend --user 0 " & pkg, 15000)
        If s1.All.Contains("suspended state: true") Then done.Add("pausiert")
        Dim bgOk = 0
        For Each op In TameOps
            Dim r = Await adb.ShellAsync($"cmd appops set {pkg} {op} ignore", 15000)
            If Not ShellFailed(r) Then bgOk += 1
        Next
        If bgOk > 0 Then done.Add("kein Hintergrund")
        If done.Count = 0 Then Return ""
        Dim b = Await adb.ShellAsync($"am set-standby-bucket {pkg} rare", 15000)
        If Not ShellFailed(b) Then done.Add("Standby")
        Await adb.ShellAsync("am force-stop " & pkg, 15000)
        Return String.Join(", ", done)
    End Function

    Private Shared ReadOnly TameOps As String() = {"RUN_IN_BACKGROUND", "RUN_ANY_IN_BACKGROUND", "WAKE_LOCK"}

    Private Async Function UntamePackageAsync(pkg As String) As Task
        Await adb.ShellAsync("pm unsuspend --user 0 " & pkg, 15000)
        For Each op In TameOps
            Await adb.ShellAsync($"cmd appops set {pkg} {op} allow", 15000)
        Next
        Await adb.ShellAsync($"am set-standby-bucket {pkg} active", 15000)
    End Function

    Private Shared Function ShellFailed(r As AdbResult) As Boolean
        Dim a = r.All
        Return r.ExitCode <> 0 OrElse a.Contains("Exception") OrElse a.Contains("Error") OrElse a.Contains("Unknown") OrElse a.Contains("not allowed")
    End Function

    ''' <summary>Fire OS schreibt "Exception occurred while executing …:" und den Grund in die nächste Zeile.</summary>
    Private Shared Function ErrorText(all As String) As String
        Dim lines = all.Split(Chars.Lf).Select(Function(l) l.Trim()).Where(Function(l) l <> "" AndAlso Not l.StartsWith("at ")).ToList()
        If lines.Count = 0 Then Return "(keine Ausgabe)"
        Dim t = lines(0)
        If t.EndsWith(":") AndAlso lines.Count > 1 Then t &= " " & lines(1)
        Return If(t.Length > 200, t.Substring(0, 200) & "…", t)
    End Function

    Private Async Function RestorePackagesCoreAsync(pkgs As List(Of String)) As Task
        Dim ok = 0, i = 0
        SetProgress(0, pkgs.Count)
        For Each pkg In pkgs
            i += 1
            If journal.ActionOf(currentDevice.Key, pkg) = "restricted" Then
                Await UntamePackageAsync(pkg)
                journal.RemovePackage(currentDevice.Key, pkg)
                Log($"↺ wieder freigegeben: {PkgLabel(pkg)}")
                ok += 1
                SetProgress(i, pkgs.Count)
                Continue For
            End If
            Dim restored = False
            If StateOf(pkg) <> PkgState.Active AndAlso Not installedPkgs.Contains(pkg) Then
                Dim r = Await adb.ShellAsync("cmd package install-existing --user 0 " & pkg, 30000)
                If Not r.All.Contains("installed for user") Then r = Await adb.ShellAsync("pm install-existing --user 0 " & pkg, 30000)
                restored = r.All.Contains("installed for user")
            End If
            Dim r2 = Await adb.ShellAsync("pm enable --user 0 " & pkg, 30000)
            If r2.All.Contains("new state: enabled") Then restored = True
            If restored Then
                journal.RemovePackage(currentDevice.Key, pkg)
                Log($"↺ wiederhergestellt: {PkgLabel(pkg)}")
                ok += 1
            Else
                Log($"✖ konnte nicht wiederherstellen: {PkgLabel(pkg)} – {AdbClient.FirstLine(r2.All)}")
            End If
            SetProgress(i, pkgs.Count)
        Next
        Await RefreshPackagesAsync()
        Log($"{ok} von {pkgs.Count} wiederhergestellt.")
    End Function

    Private Function PkgLabel(pkg As String) As String
        Dim e = Catalog.Find(pkg)
        Return If(e IsNot Nothing, $"{e.Name} ({pkg})", pkg)
    End Function

    Private Async Function DebloatSelectedAsync() As Task
        If Not RequireDevice() Then Return
        Dim sel = lvDebloat.CheckedItems.Cast(Of ListViewItem)().Select(Function(i) DirectCast(i.Tag, CatalogEntry)).ToList()
        If sel.Count = 0 Then Log("Nichts angehakt.") : Return
        Dim experts = sel.Where(Function(c) c.Risk = Risk.Experte).ToList()
        If experts.Count > 0 Then
            Dim msg = "Du hast Experten-Pakete ausgewählt. Die können Amazon-Konto, Appstore oder Datum/Uhrzeit kaputt machen:" & vbLf & vbLf &
                      String.Join(vbLf, experts.Select(Function(c) "• " & c.Name)) & vbLf & vbLf & "Trotzdem fortfahren? (Lässt sich wiederherstellen.)"
            If MessageBox.Show(Me, msg, "Achtung", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) <> DialogResult.Yes Then Return
        End If
        Dim targets = sel.Where(Function(c) StateOf(c.Package) = PkgState.Active OrElse StateOf(c.Package) = PkgState.Unknown).Select(Function(c) c.Package).ToList()
        If targets.Count = 0 Then Log("Alle ausgewählten Apps sind schon abgeschaltet.") : Return
        Dim clear = chkClearData.Checked
        Await RunBusy("Debloat läuft …", Async Function()
                                            Await DisablePackagesCoreAsync(targets, clear)
                                        End Function)
    End Function

    Private Async Function RestoreSelectedAsync() As Task
        If Not RequireDevice() Then Return
        Dim targets = lvDebloat.CheckedItems.Cast(Of ListViewItem)().Select(Function(i) DirectCast(i.Tag, CatalogEntry).Package).
                      Where(Function(p) StateOf(p) = PkgState.Disabled OrElse StateOf(p) = PkgState.Removed OrElse StateOf(p) = PkgState.Restricted).ToList()
        If targets.Count = 0 Then Log("Keine abgeschalteten Apps angehakt.") : Return
        Await RunBusy("Stelle wieder her …", Function() RestorePackagesCoreAsync(targets))
    End Function

    Private Async Function AppsDisableAsync() As Task
        If Not RequireDevice() Then Return
        Dim sel = lvApps.SelectedItems.Cast(Of ListViewItem)().Select(Function(i) i.Text).ToList()
        If sel.Count = 0 Then Log("Keine App markiert.") : Return
        Dim blocked = sel.Where(Function(p) hardBlocked.Contains(p)).ToList()
        If blocked.Count > 0 Then
            MessageBox.Show(Me, "Diese System-Apps werden nicht angefasst, sonst startet das Tablet nicht mehr richtig:" & vbLf & String.Join(vbLf, blocked), "Geschützt", MessageBoxButtons.OK, MessageBoxIcon.Stop)
            sel = sel.Except(blocked).ToList()
            If sel.Count = 0 Then Return
        End If
        If sel.Contains("com.amazon.firelauncher") Then
            If MessageBox.Show(Me, "Den Fire Launcher (Startbildschirm) nur abschalten, wenn ein anderer Launcher installiert ist – sonst siehst du einen leeren Bildschirm. Fortfahren?", "Fire Launcher", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) <> DialogResult.Yes Then Return
        End If
        Dim targets = sel.Where(Function(p) StateOf(p) = PkgState.Active).ToList()
        If targets.Count = 0 Then Log("Die markierten Apps sind schon abgeschaltet.") : Return
        Await RunBusy("Schalte Apps ab …", Async Function()
                                              Await DisablePackagesCoreAsync(targets, False)
                                          End Function)
    End Function

    Private Async Function InstallApksAsync() As Task
        If Not RequireDevice() Then Return
        Using dlg As New OpenFileDialog With {.Filter = AppFileFilter, .Multiselect = True, .Title = "APK auswählen"}
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
            Dim files = dlg.FileNames
            Await RunBusy("Installiere APKs …", Async Function()
                                                   Dim i = 0
                                                   SetProgress(0, files.Length)
                                                   For Each f In files
                                                       i += 1
                                                       Log("Installiere " & Path.GetFileName(f) & " …")
                                                       Dim res = Await InstallAppFileAsync(f)
                                                       Log(If(res.Ok, "✔ installiert", "✖ " & res.Message))
                                                       SetProgress(i, files.Length)
                                                   Next
                                                   Await RefreshPackagesAsync()
                                               End Function)
        End Using
    End Function

#End Region

#Region "Einstellungen, DNS, Boost"

    ''' <summary>Setzt eine Einstellung und merkt sich vorher den Originalwert.</summary>
    Private Async Function PutSettingAsync(ns As String, key As String, value As String) As Task(Of Boolean)
        Dim dj = journal.ForDevice(currentDevice.Key)
        Dim k = ns & "/" & key
        If Not dj.Settings.ContainsKey(k) Then
            Dim old = (Await adb.ShellAsync($"settings get {ns} {key}", 15000)).Output.Trim()
            dj.Settings(k) = If(old = "", "null", old)
            journal.Save()
        End If
        Dim r = Await adb.ShellAsync($"settings put {ns} {key} {value}", 15000)
        Dim ok = r.ExitCode = 0 AndAlso Not r.All.Contains("Exception")
        If Not ok Then Log($"✖ Einstellung {key}: {AdbClient.FirstLine(r.All)}")
        Return ok
    End Function

    Private Async Function ApplyTweaksCoreAsync(list As List(Of SettingTweak)) As Task
        For Each t In list
            Dim allOk = True
            For Each c In t.Changes
                If Not Await PutSettingAsync(c.Ns, c.Key, c.Value) Then allOk = False
            Next
            Log(If(allOk, "✔ ", "✖ ") & t.Title)
        Next
    End Function

    Private Async Function SetAnimationsCoreAsync(v As String) As Task
        For Each key In {"window_animation_scale", "transition_animation_scale", "animator_duration_scale"}
            Await PutSettingAsync("global", key, v)
        Next
        Log($"✔ Animationen auf {v.Replace(".", ",")}× gesetzt.")
    End Function

    Private Function RequirePrivateDns() As Boolean
        If currentDevice IsNot Nothing AndAlso currentDevice.Sdk > 0 AndAlso currentDevice.Sdk < 28 Then
            MessageBox.Show(Me, "Private DNS gibt es erst ab Fire OS 7 (Android 9). Dein Tablet ist zu alt dafür – Debloat und Amazon-Werbung abschalten gehen aber.", "Nicht möglich", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return False
        End If
        Return True
    End Function

    Private Sub UpdateDnsInput()
        Dim o = TryCast(cmbDns.SelectedItem, DnsOption)
        If o Is Nothing Then Return
        txtDnsInput.Visible = o.NeedsInput
        txtDnsInput.PlaceholderText = If(o.Host.Contains("{id}"), "NextDNS-ID, z. B. abc123", "dns.example.de")
        lblDnsHint.Text = o.Hint & If(o.NeedsInput, "", "   (Server: " & o.Host & ")")
    End Sub

    Private Shared ReadOnly HostRegex As New Regex("^(?=.{1,253}$)[A-Za-z0-9]([A-Za-z0-9-]{0,62}[A-Za-z0-9])?(\.[A-Za-z0-9]([A-Za-z0-9-]{0,62}[A-Za-z0-9])?)+$")

    Private Function GetSelectedDnsHost(showErrors As Boolean) As String
        Dim o = TryCast(cmbDns.SelectedItem, DnsOption)
        If o Is Nothing Then Return Nothing
        Dim host = o.Host
        If o.NeedsInput Then
            Dim input = txtDnsInput.Text.Trim()
            host = If(host.Contains("{id}"), host.Replace("{id}", input), input)
            If input = "" Then host = ""
        End If
        If Not HostRegex.IsMatch(host) Then
            If showErrors Then MessageBox.Show(Me, "Bitte einen gültigen DNS-Hostnamen bzw. eine NextDNS-ID eingeben.", "Werbeblocker-DNS", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return Nothing
        End If
        Return host
    End Function

    Private Async Function SetDnsCoreAsync(host As String) As Task
        Await PutSettingAsync("global", "private_dns_specifier", host)
        Await PutSettingAsync("global", "private_dns_mode", "hostname")
        Log("✔ Werbeblocker-DNS aktiv: " & host)
        Await ReadDnsStateAsync()
    End Function

    Private Async Function DnsOffCoreAsync() As Task
        Await PutSettingAsync("global", "private_dns_mode", "off")
        Log("DNS-Werbeblocker ausgeschaltet.")
        Await ReadDnsStateAsync()
    End Function

    Private Async Function ReadDnsStateAsync() As Task
        If currentDevice Is Nothing Then Return
        Dim r = Await adb.ShellAsync("settings get global private_dns_mode; settings get global private_dns_specifier", 15000)
        Dim lines = r.Output.Split(Chars.Lf).Select(Function(l) l.Trim()).ToArray()
        Dim mode = If(lines.Length > 0, lines(0), "")
        Dim spec = If(lines.Length > 1, lines(1), "")
        If mode = "hostname" AndAlso spec <> "" AndAlso spec <> "null" Then
            lblDnsState.Text = "Status: AKTIV – " & spec
            lblDnsState.ForeColor = Theme.Good
        Else
            lblDnsState.Text = "Status: aus (" & If(mode = "" OrElse mode = "null", "Standard", mode) & ")"
            lblDnsState.ForeColor = Theme.Warn
        End If
    End Function

    ''' <summary>Löst Werbe-Domains auf dem Tablet auf: 0.0.0.0 / nicht auflösbar = geblockt.</summary>
    Private Async Function TestDnsCoreAsync() As Task
        Await Task.Delay(1500) ' Android braucht kurz, bis der neue DNS greift
        Dim control = Await ResolveOnDeviceAsync(DnsOptions.ControlDomain)
        If control Is Nothing OrElse IsBlockedIp(control) Then
            Log($"⚠ {DnsOptions.ControlDomain} ist nicht erreichbar – das Tablet hat gerade kein Internet. Ist der DNS-Server richtig? Sonst 'Ausschalten' klicken.")
            Return
        End If
        Dim blocked = 0
        For Each d In DnsOptions.AdTestDomains
            Dim ip = Await ResolveOnDeviceAsync(d)
            Dim isBlocked = ip Is Nothing OrElse IsBlockedIp(ip)
            If isBlocked Then blocked += 1
            Log($"{If(isBlocked, "✔ geblockt", "✖ erreichbar")}: {d}{If(ip IsNot Nothing, " → " & ip, "")}")
        Next
        Log($"Werbeblock-Test: {blocked} von {DnsOptions.AdTestDomains.Length} Werbe-Servern geblockt. Normale Seiten laufen ({DnsOptions.ControlDomain} → {control}).")
    End Function

    Private Async Function ResolveOnDeviceAsync(domain As String) As Task(Of String)
        Dim r = Await adb.ShellAsync($"ping -c 1 -W 2 {domain}", 15000)
        Dim m = Regex.Match(r.All, "PING [^\s]+ \(([0-9a-fA-F:.]+)\)")
        Return If(m.Success, m.Groups(1).Value, Nothing)
    End Function

    Private Shared Function IsBlockedIp(ip As String) As Boolean
        Return ip = "0.0.0.0" OrElse ip.StartsWith("127.") OrElse ip = "::" OrElse ip = "::1"
    End Function

    Private Async Function BlockAmazonAdsAsync() As Task
        If Not RequireDevice() Then Return
        Dim host = If(currentDevice.Sdk >= 28 OrElse currentDevice.Sdk = 0, GetSelectedDnsHost(False), Nothing)
        Await RunBusy("Blocke Amazon-Werbung …", Async Function()
                                                    Await RefreshPackagesAsync()
                                                    Dim pkgs = Catalog.ByCategory(Catalog.CatAds).Where(Function(c) c.Risk = Risk.Empfohlen AndAlso StateOf(c.Package) = PkgState.Active).Select(Function(c) c.Package).ToList()
                                                    If pkgs.Count > 0 Then Await DisablePackagesCoreAsync(pkgs, False) Else Log("Werbe-Apps sind schon abgeschaltet.")
                                                    Await ApplyTweaksCoreAsync(Tweaks.AdTweaks)
                                                    If host IsNot Nothing Then
                                                        Await SetDnsCoreAsync(host)
                                                        Await TestDnsCoreAsync()
                                                    ElseIf currentDevice.Sdk < 28 Then
                                                        Log("Private DNS geht erst ab Fire OS 7 – übersprungen.")
                                                    Else
                                                        Log("DNS übersprungen: Bitte unter 'Werbeblocker' einen gültigen DNS auswählen.")
                                                    End If
                                                    Log("Amazon-Werbung ist geblockt. Tipp: Tablet einmal neu starten.")
                                                End Function)
    End Function

    Private Async Function TurboBoostAsync() As Task
        If Not RequireDevice() Then Return
        If MessageBox.Show(Me, "Turbo-Boost jetzt starten?" & vbLf & vbLf &
                           "• Empfohlene Amazon-Apps (Werbung, Tracking, Alexa) abschalten" & vbLf &
                           "• Amazon-Werbeeinstellungen aus" & vbLf &
                           "• Werbeblocker-DNS aktivieren" & vbLf &
                           "• Animationen 0,5×, Cache leeren, Hintergrund-Apps beenden" & vbLf & vbLf &
                           "Alles bleibt über 'Alles rückgängig machen' umkehrbar.", "Turbo-Boost", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        Dim host = GetSelectedDnsHost(False)
        If host Is Nothing Then host = DnsOptions.All(0).Host
        Await RunBusy("Turbo-Boost läuft …", Async Function()
                                                Dim before = Await ReadStatsAsync()
                                                Await RefreshPackagesAsync()
                                                Dim targets = Catalog.Entries.Where(Function(c) c.Risk = Risk.Empfohlen AndAlso StateOf(c.Package) = PkgState.Active).Select(Function(c) c.Package).ToList()
                                                Log($"Schalte {targets.Count} Amazon-Apps ab …")
                                                Dim res = If(targets.Count > 0, Await DisablePackagesCoreAsync(targets, False), (0, 0, 0))
                                                Await ApplyTweaksCoreAsync(Tweaks.AdTweaks)
                                                If currentDevice.Sdk >= 28 OrElse currentDevice.Sdk = 0 Then
                                                    Await SetDnsCoreAsync(host)
                                                Else
                                                    Log("Private DNS geht erst ab Fire OS 7 – übersprungen.")
                                                End If
                                                Await SetAnimationsCoreAsync("0.5")
                                                Log("Leere App-Cache …")
                                                Await adb.ShellAsync("pm trim-caches 999G", 300000)
                                                Await adb.ShellAsync("am kill-all", 30000)
                                                Await Task.Delay(1500)
                                                Dim after = Await ReadStatsAsync()
                                                UpdateStatsLabels(after)
                                                If currentDevice.Sdk >= 28 OrElse currentDevice.Sdk = 0 Then Await TestDnsCoreAsync()
                                                Log("════════ Turbo-Boost fertig ════════")
                                                Log($"Apps abgeschaltet: {res.Item1}   gezähmt: {res.Item2}   blockiert: {res.Item3}")
                                                Log($"Freier RAM: {before.RamFree} → {after.RamFree}    Freier Speicher: {before.DataFree} → {after.DataFree}")
                                                Log("Tipp: Tablet jetzt einmal neu starten (Speed › Tablet neu starten).")
                                            End Function)
    End Function

    Private Async Function UndoAllAsync() As Task
        If Not RequireDevice() Then Return
        Dim dj = journal.ForDevice(currentDevice.Key)
        If dj.Packages.Count = 0 AndAlso dj.Settings.Count = 0 Then
            Log("Für dieses Tablet gibt es nichts rückgängig zu machen.")
            Return
        End If
        If MessageBox.Show(Me, $"Alle Änderungen von Fire Booster an diesem Tablet zurücknehmen?{vbLf}{vbLf}{dj.Packages.Count} Apps und {dj.Settings.Count} Einstellungen.", "Alles rückgängig", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        Await RunBusy("Mache alles rückgängig …", Async Function()
                                                     Await RefreshPackagesAsync()
                                                     If dj.Packages.Count > 0 Then Await RestorePackagesCoreAsync(dj.Packages.Select(Function(p) p.Package).ToList())
                                                     For Each kv In dj.Settings.ToList()
                                                         Dim parts = kv.Key.Split("/"c)
                                                         If parts.Length <> 2 Then Continue For
                                                         Dim r = If(kv.Value = "null",
                                                                    Await adb.ShellAsync($"settings delete {parts(0)} {parts(1)}", 15000),
                                                                    Await adb.ShellAsync($"settings put {parts(0)} {parts(1)} {kv.Value}", 15000))
                                                         If r.ExitCode = 0 Then dj.Settings.Remove(kv.Key)
                                                     Next
                                                     journal.Save()
                                                     Log("↺ Einstellungen zurückgesetzt.")
                                                     Await ReadDnsStateAsync()
                                                     If dj.Packages.Count > 0 OrElse dj.Settings.Count > 0 Then
                                                         Log($"Noch offen: {dj.Packages.Count} Apps, {dj.Settings.Count} Einstellungen (siehe Protokoll).")
                                                     Else
                                                         Log("Alles rückgängig gemacht. Tipp: Tablet neu starten.")
                                                     End If
                                                 End Function)
    End Function

#End Region

#Region "Hilfen"

    Private Function RequireDevice() As Boolean
        If currentDevice IsNot Nothing Then Return True
        MessageBox.Show(Me, "Es ist kein Tablet verbunden (oder es wurde noch nicht erlaubt). Anleitung auf der Startseite.", "Kein Tablet", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Return False
    End Function

    Private Async Function RunBusy(title As String, work As Func(Of Task)) As Task
        If busy Then
            Log("Bitte warten – es läuft noch eine Aktion.")
            Return
        End If
        busy = True
        SetUiEnabled(False)
        statusLabel.Text = title
        progress.Style = ProgressBarStyle.Marquee
        Try
            Await work()
        Catch ex As Exception
            Log("Fehler: " & ex.Message)
        Finally
            busy = False
            SetUiEnabled(True)
            progress.Style = ProgressBarStyle.Blocks
            progress.Value = 0
            statusLabel.Text = "Bereit"
        End Try
    End Function

    Private Sub SetProgress(value As Integer, max As Integer)
        If max <= 0 Then Return
        progress.Style = ProgressBarStyle.Blocks
        progress.Maximum = max
        progress.Value = Math.Min(value, max)
    End Sub

    Private Sub SetUiEnabled(enabled As Boolean)
        contentHost.Enabled = enabled
        deviceCombo.Enabled = enabled
        refreshButton.Enabled = enabled
        UseWaitCursor = Not enabled
    End Sub

    Private Sub Log(message As String)
        If InvokeRequired Then
            BeginInvoke(New Action(Of String)(AddressOf Log), message)
            Return
        End If
        logBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}")
    End Sub

    Private Sub OpenUrl(target As String)
        Try
            Process.Start(New ProcessStartInfo(target) With {.UseShellExecute = True})
        Catch ex As Exception
            Log("Konnte nicht öffnen: " & ex.Message)
        End Try
    End Sub

#End Region

End Class
