' Fire Booster – von FGSeRaser (https://github.com/FGSeRaser)
' Paketliste basiert auf Fire-Tools von mrhaydendp (MIT-Lizenz), erweitert und auf Deutsch eingeteilt.

Public Enum Risk
    Empfohlen
    [Optional]
    Experte
End Enum

Public Class CatalogEntry
    Public Property Package As String
    Public Property Name As String
    Public Property Description As String
    Public Property Category As String
    Public Property Risk As Risk

    Public ReadOnly Property RiskText As String
        Get
            Select Case Risk
                Case Risk.Empfohlen : Return "Empfohlen"
                Case Risk.Optional : Return "Optional"
                Case Else : Return "Nur Experten"
            End Select
        End Get
    End Property
End Class

Public Module Catalog
    Public Const CatAds As String = "Amazon-Werbung"
    Public Const CatTracking As String = "Tracking & Telemetrie"
    Public Const CatAlexa As String = "Alexa"
    Public Const CatApps As String = "Amazon-Apps"
    Public Const CatKids As String = "Kinder & Profile"
    Public Const CatGeo As String = "Karten & Standort"
    Public Const CatSystem As String = "System (nur Experten)"

    Public ReadOnly CategoryOrder As String() = {CatAds, CatTracking, CatAlexa, CatApps, CatKids, CatGeo, CatSystem}

    ''' <summary>Pakete für Fire-OS-Updates – separat, weil das kein Debloat ist.</summary>
    Public ReadOnly OtaPackages As String() = {
        "com.amazon.device.software.ota",
        "com.amazon.device.software.ota.override",
        "com.amazon.kindle.otter.oobe.forced.ota"
    }

    Public ReadOnly Entries As New List(Of CatalogEntry)

    Private Sub Add(pkg As String, name As String, desc As String, cat As String, r As Risk)
        Entries.Add(New CatalogEntry With {.Package = pkg, .Name = name, .Description = desc, .Category = cat, .Risk = r})
    End Sub

    Public Function Find(pkg As String) As CatalogEntry
        Return Entries.FirstOrDefault(Function(e) e.Package = pkg)
    End Function

    Public Function ByCategory(cat As String) As IEnumerable(Of CatalogEntry)
        Return Entries.Where(Function(e) e.Category = cat)
    End Function

    Sub New()
        ' ── Amazon-Werbung ──────────────────────────────────────────────
        Add("com.amazon.kindle.kso", "Spezialangebote (Sperrbildschirm-Werbung)", "Zeigt Werbung auf dem Sperrbildschirm und in der Benachrichtigungsleiste.", CatAds, Risk.Empfohlen)
        Add("com.amazon.firespotlight", "Appstore-Spotlight", "Werbe-Kacheln und App-Empfehlungen auf dem Startbildschirm.", CatAds, Risk.Empfohlen)
        Add("com.amazon.device.sale.service", "Amazon-Verkaufsangebote", "Blendet Deals und Verkaufsaktionen ein.", CatAds, Risk.Empfohlen)
        Add("com.amazon.hybridadidservice", "Werbe-ID-Dienst", "Verwaltet die Werbe-ID für personalisierte Werbung.", CatAds, Risk.Empfohlen)
        Add("com.amazon.advertisingidsettings", "Werbe-ID-Einstellungen", "Einstellungsseite zur Werbe-ID.", CatAds, Risk.Empfohlen)
        Add("com.amazon.readynowcore", "On Deck", "Lädt ungefragt Videos/Inhalte als Werbung herunter und füllt den Speicher.", CatAds, Risk.Empfohlen)
        Add("com.android.protips", "Startbildschirm-Tipps", "Tipps- und Hinweis-Einblendungen.", CatAds, Risk.Empfohlen)
        Add("com.amazon.kor.demo", "Händler-Demo", "Vorführmodus für Läden.", CatAds, Risk.Empfohlen)
        Add("com.amazon.imdb.tv.mobile.app", "Freevee (IMDb)", "Werbefinanzierte Video-App.", CatAds, Risk.Empfohlen)

        ' ── Tracking & Telemetrie ───────────────────────────────────────
        Add("com.amazon.device.metrics", "Geräte-Metriken", "Sendet Nutzungsdaten an Amazon.", CatTracking, Risk.Empfohlen)
        Add("com.amazon.client.metrics", "Client-Metriken", "Sammelt App-Nutzungsdaten.", CatTracking, Risk.Empfohlen)
        Add("com.amazon.client.metrics.api", "Client-Metriken-API", "Schnittstelle der Metriken.", CatTracking, Risk.Empfohlen)
        Add("com.amazon.dp.logger", "DP-Logger", "Protokolliert Gerätedaten.", CatTracking, Risk.Empfohlen)
        Add("com.amazon.wirelessmetrics.service", "WLAN-Metriken", "Sendet Netzwerk-Statistiken.", CatTracking, Risk.Empfohlen)
        Add("com.amazon.minerva.client.api", "Minerva-Telemetrie", "Telemetrie-Schnittstelle.", CatTracking, Risk.Empfohlen)
        Add("com.fireos.usagestats.proxy", "Nutzungsstatistik-Proxy", "Leitet Nutzungsstatistiken weiter.", CatTracking, Risk.Empfohlen)
        Add("com.fireos.arcus.proxy", "Arcus-Proxy", "Fernkonfiguration/Datenerhebung.", CatTracking, Risk.Empfohlen)
        Add("com.amazon.nimh", "Arcus-Client", "Fernkonfiguration/Datenerhebung.", CatTracking, Risk.Empfohlen)
        Add("com.amazon.platform", "Metrik-Dienst", "Metrik-Dienst (wird von der Wetter-App gebraucht).", CatTracking, Risk.Empfohlen)
        Add("com.amazon.connectivitydiag", "Verbindungsdiagnose", "Diagnose-Daten zur Verbindung.", CatTracking, Risk.Optional)
        Add("com.amazon.shpm", "Versandmodus", "Werks-Versandmodus.", CatTracking, Risk.Optional)

        ' ── Alexa ───────────────────────────────────────────────────────
        Add("com.amazon.dee.app", "Alexa", "Alexa-App.", CatAlexa, Risk.Empfohlen)
        Add("com.amazon.dee.alexaonandroidos", "Alexa (System)", "Alexa-Systemintegration.", CatAlexa, Risk.Empfohlen)
        Add("com.amazon.tablet.voiceassistant", "Alexa-Sprachassistent", "Wake-Word und Sprachsteuerung.", CatAlexa, Risk.Empfohlen)
        Add("amazon.speech.sim", "Alexa-Spracherkennung", "Spracherkennungs-Dienst.", CatAlexa, Risk.Empfohlen)
        Add("com.amazon.afe.app", "Tippen für Alexa", "Alexa per Tippen.", CatAlexa, Risk.Empfohlen)
        Add("com.amazon.alexa.multimodal.gemini", "Alexa-Karten", "Alexa-Bildschirmkarten.", CatAlexa, Risk.Empfohlen)
        Add("com.amazon.alexa.youtube.app", "Alexa-YouTube-Player", "YouTube über Alexa.", CatAlexa, Risk.Empfohlen)
        Add("com.amazon.cardinal", "Alexa-Videoplayer", "Video über Alexa.", CatAlexa, Risk.Empfohlen)
        Add("com.amazon.smartgenie", "Geräte-Dashboard", "Smart-Home-Dashboard.", CatAlexa, Risk.Empfohlen)
        Add("com.amazon.comms.kids", "Alexa-Kommunikation", "Anrufe/Drop-In.", CatAlexa, Risk.Empfohlen)
        Add("amazon.jackson19", "Jackson19", "Alexa-Kommunikationsdienst.", CatAlexa, Risk.Empfohlen)
        Add("com.amazon.tcomm", "Kommunikationsdienste", "Amazon Communication Services.", CatAlexa, Risk.Optional)
        Add("com.amazon.tcomm.client", "Kommunikations-Bibliothek", "Amazon Communication Services Client.", CatAlexa, Risk.Optional)
        Add("com.amazon.tcomm.jackson", "Kommunikationsdienst (Jackson)", "Amazon Communication Service.", CatAlexa, Risk.Optional)
        Add("com.amazon.communication.discovery", "Kommunikations-Suche", "Geräteerkennung für Anrufe.", CatAlexa, Risk.Optional)

        ' ── Amazon-Apps ─────────────────────────────────────────────────
        Add("com.amazon.avod", "Prime Video", "Amazon Prime Video.", CatApps, Risk.Optional)
        Add("com.amazon.kindle", "Kindle", "E-Books lesen.", CatApps, Risk.Optional)
        Add("com.amazon.webapp", "Kindle-Shop", "Kindle-Shop.", CatApps, Risk.Optional)
        Add("com.amazon.mp3", "Amazon Music", "Amazon Music.", CatApps, Risk.Optional)
        Add("com.amazon.photos", "Amazon Photos", "Amazon Photos.", CatApps, Risk.Optional)
        Add("com.amazon.photos.importer", "Photos-Import", "Foto-Import für Amazon Photos.", CatApps, Risk.Optional)
        Add("com.amazon.windowshop", "Amazon Shopping", "Amazon-Shop-App.", CatApps, Risk.Optional)
        Add("com.audible.application.kindle", "Audible", "Hörbücher.", CatApps, Risk.Optional)
        Add("com.goodreads.kindle", "Goodreads", "Buch-Community.", CatApps, Risk.Optional)
        Add("com.amazon.weather", "Wetter", "Wetter-App.", CatApps, Risk.Optional)
        Add("com.amazon.iris", "Nachrichten", "News-App.", CatApps, Risk.Optional)
        Add("com.amazon.zico", "Dokumente", "Dokumente-App.", CatApps, Risk.Optional)
        Add("com.kingsoft.office.amz", "WPS Office", "Office-App.", CatApps, Risk.Optional)
        Add("com.amazon.kindle.personal_video", "Meine Videos", "Video-Sammlung.", CatApps, Risk.Optional)
        Add("com.amazon.bioscope", "Amazon VideoStore", "Video-Shop.", CatApps, Risk.Optional)
        Add("com.amazon.tv.launcher", "Amazon VideoStore (TV)", "Video-Shop-Oberfläche.", CatApps, Risk.Optional)
        Add("com.amazon.hedwig", "Fire-TV-Kanäle", "Kanäle für Fire TV.", CatApps, Risk.Optional)
        Add("com.amazon.ags.app", "GameCircle", "Amazon-Spieledienst.", CatApps, Risk.Optional)
        Add("com.amazon.recess", "Amazon Recess", "Spiele-/Inhalte-Dienst.", CatApps, Risk.Optional)
        Add("com.amazon.csapp", "Hilfe-App", "Amazon-Hilfe.", CatApps, Risk.Optional)
        Add("com.amazon.ods.kindleconnect", "Mayday-Bildschirmfreigabe", "Fernhilfe durch Amazon.", CatApps, Risk.Optional)
        Add("com.amazon.legalsettings", "Rechtliche Hinweise", "Rechtstexte.", CatApps, Risk.Optional)
        Add("com.amazon.wallpaper", "Amazon-Hintergründe", "Hintergrundbilder.", CatApps, Risk.Optional)
        Add("com.android.email", "E-Mail (AOSP)", "Einfache E-Mail-App.", CatApps, Risk.Optional)
        Add("com.android.quicksearchbox", "Suche", "Schnellsuche.", CatApps, Risk.Optional)
        Add("com.android.dreams.basic", "Bildschirmschoner", "Bildschirmschoner.", CatApps, Risk.Optional)
        Add("com.amazon.speakscreen", "Auswahl vorlesen", "Vorlesefunktion.", CatApps, Risk.Optional)
        Add("com.amazon.logan", "VoiceView", "Bildschirmleser (Bedienungshilfe).", CatApps, Risk.Optional)
        Add("com.amazon.kindle.unifiedSearch", "Einheitliche Suche", "Suche im Fire Launcher.", CatApps, Risk.Optional)

        ' ── Kinder & Profile ────────────────────────────────────────────
        Add("com.amazon.tahoe", "Amazon Kids+", "Kinderbereich – nicht deaktivieren, wenn Kinderprofile genutzt werden!", CatKids, Risk.Optional)
        Add("com.amazon.cloud9.kids", "Kinder-Browser", "Browser im Kinderbereich.", CatKids, Risk.Optional)
        Add("com.amazon.parentalcontrols", "Jugendschutz", "Elterliche Kontrolle.", CatKids, Risk.Optional)
        Add("com.amazon.pm", "Eltern-Überwachung", "Überwachungsdienst für Eltern.", CatKids, Risk.Optional)
        Add("com.amazon.h2settingsfortablet", "Profile & Familienbibliothek", "Profilverwaltung.", CatKids, Risk.Optional)

        ' ── Karten & Standort ───────────────────────────────────────────
        Add("com.amazon.geo.client.maps", "Amazon Maps", "Karten-App.", CatGeo, Risk.Optional)
        Add("com.amazon.geo.mapsv2", "Karten-API v2", "Kartendienst für Apps.", CatGeo, Risk.Optional)
        Add("com.amazon.geo.mapsv3.resources", "Karten-API v3 (Daten)", "Kartendienst für Apps.", CatGeo, Risk.Optional)
        Add("com.amazon.geo.mapsv3.services", "Karten-API v3 (Dienste)", "Kartendienst für Apps.", CatGeo, Risk.Optional)
        Add("com.here.odnp.service", "HERE-Ortung", "Standortbestimmung über WLAN.", CatGeo, Risk.Optional)

        ' ── System (nur Experten) ───────────────────────────────────────
        Add("com.amazon.venezia", "Amazon Appstore", "Ohne Appstore keine Amazon-Apps/Updates.", CatSystem, Risk.Experte)
        Add("com.amazon.identity.auth.device.authorization", "Amazon-Anmeldung (MAP)", "Kann die Amazon-Kontoanmeldung kaputt machen!", CatSystem, Risk.Experte)
        Add("com.amazon.imp", "Identity Mobile Platform", "Konto/Identität.", CatSystem, Risk.Experte)
        Add("com.amazon.dcp", "Device Middleware (DCP)", "Konto-/Geräte-Middleware.", CatSystem, Risk.Experte)
        Add("com.amazon.dcp.contracts.framework.library", "DCP-Framework", "Konto-/Geräte-Middleware.", CatSystem, Risk.Experte)
        Add("com.amazon.dcp.contracts.library", "DCP-Plattform", "Konto-/Geräte-Middleware.", CatSystem, Risk.Experte)
        Add("com.amazon.dcpms.fos.service", "DCPMS-Dienst", "Geräteverwaltung.", CatSystem, Risk.Experte)
        Add("com.amazon.dpcclient", "DCPC-Client", "Geräteverwaltung.", CatSystem, Risk.Experte)
        Add("com.amazon.device.messaging", "Amazon Device Messaging", "Push-Nachrichten für Amazon-Apps.", CatSystem, Risk.Experte)
        Add("com.amazon.device.sync", "Sync-Dienst", "Synchronisation.", CatSystem, Risk.Experte)
        Add("com.amazon.device.sync.sdk.internal", "Sync-SDK", "Synchronisation.", CatSystem, Risk.Experte)
        Add("com.amazon.sync.provider.ipc", "Sync-Executor", "Synchronisation.", CatSystem, Risk.Experte)
        Add("com.amazon.sync.service", "Sync-Service", "Synchronisation.", CatSystem, Risk.Experte)
        Add("com.amazon.appverification", "App-Verifizierung", "Prüft Apps.", CatSystem, Risk.Experte)
        Add("com.amazon.application.compatibility.enforcer", "Kompatibilitäts-Prüfung", "Prüft App-Kompatibilität.", CatSystem, Risk.Experte)
        Add("com.amazon.kindle.otter.oobe", "Geräte-Einrichtung", "Nötig, um Datum/Uhrzeit/Zeitzone zu ändern!", CatSystem, Risk.Experte)
        Add("com.amazon.kindle.rdmdeviceadmin", "Fernverwaltung", "Gerät orten/sperren.", CatSystem, Risk.Experte)
        Add("com.amazon.platform.fdra", "Werksreset-Verwaltung", "Werksreset-Allowlist.", CatSystem, Risk.Experte)
        Add("com.amazon.securitysyncclient", "Sicherheits-Sync", "Sicherheits-Synchronisation.", CatSystem, Risk.Experte)
        Add("com.amazon.sharingservice.android.client.proxy", "Teilen-Dienst", "Amazon-Teilen.", CatSystem, Risk.Experte)
        Add("com.amazon.providers.contentsupport", "Content-Support", "Inhalteverwaltung.", CatSystem, Risk.Experte)
        Add("com.amazon.media.session.monitor", "Medien-Sitzungen", "Überwacht Medienwiedergabe.", CatSystem, Risk.Experte)
        Add("com.amazon.cloud9.contentservice", "Silk-Inhaltedienst", "Silk-Browser-Dienst.", CatSystem, Risk.Experte)
        Add("com.amazon.cloud9.systembrowserprovider", "Silk-Systembrowser", "Systembrowser-Anbieter.", CatSystem, Risk.Experte)
        Add("com.android.bookmarkprovider", "Lesezeichen-Anbieter", "Lesezeichen.", CatSystem, Risk.Experte)
        Add("com.android.providers.partnerbookmarks", "Partner-Lesezeichen", "Lesezeichen.", CatSystem, Risk.Experte)
        Add("com.android.providers.downloads.ui", "Downloads-App", "Download-Liste.", CatSystem, Risk.Experte)
        Add("com.android.carrierconfig", "Mobilfunk-Konfiguration", "Mobilfunkeinstellungen.", CatSystem, Risk.Experte)
        Add("com.amazon.whisperlink.core.android", "Whisperplay", "Geräte-zu-Geräte-Dienst.", CatSystem, Risk.Experte)
        Add("com.amazon.whisperplay.contracts", "Whisperlink-SDK", "Geräte-zu-Geräte-Dienst.", CatSystem, Risk.Experte)
        Add("com.amazon.whisperplay.service.install", "Whisperlink-Installer", "Geräte-zu-Geräte-Dienst.", CatSystem, Risk.Experte)
        Add("com.amazon.tv.ottssocompanionapp", "TV-Anbieter-SSO", "Anmeldung für TV-Anbieter.", CatSystem, Risk.Experte)
        Add("com.amazon.alta.h2clientservice", "Profil-Dienst (H2)", "Profilverwaltung.", CatSystem, Risk.Experte)
        Add("com.amazon.diode", "Diode", "Systemdienst.", CatSystem, Risk.Experte)
        Add("com.amazon.charles", "Charles", "Systemdienst.", CatSystem, Risk.Experte)
        Add("com.amazon.aca", "ACA", "Systemdienst.", CatSystem, Risk.Experte)
        Add("com.amazon.dp.contacts", "Kontakte-Sync", "Kontakte synchronisieren.", CatSystem, Risk.Experte)
        Add("com.amazon.dp.fbcontacts", "Facebook-Kontakte-Sync", "Kontakte synchronisieren.", CatSystem, Risk.Experte)
        Add("com.amazon.fireos.cirruscloud", "Cirrus Cloud", "Cloud-Dienst.", CatSystem, Risk.Experte)
    End Sub
End Module

''' <summary>Amazon-Einstellungen (settings put …), die Werbung und Tracking steuern.</summary>
Public Class SettingTweak
    Public Property Id As String
    Public Property Title As String
    Public Property Description As String
    Public Property Changes As (Ns As String, Key As String, Value As String)()
End Class

Public Module Tweaks
    Public ReadOnly AdTweaks As New List(Of SettingTweak) From {
        New SettingTweak With {
            .Id = "lockads", .Title = "Sperrbildschirm-Werbung aus",
            .Description = "Schaltet die Amazon-Werbung auf dem Sperrbildschirm ab.",
            .Changes = {("global", "LOCKSCREEN_AD_ENABLED", "0")}},
        New SettingTweak With {
            .Id = "adid", .Title = "Personalisierte Werbung / Werbe-ID begrenzen",
            .Description = "Amazon darf deine Werbe-ID nicht mehr für interessenbasierte Werbung nutzen.",
            .Changes = {("secure", "limit_ad_tracking", "1")}},
        New SettingTweak With {
            .Id = "usage", .Title = "Nutzungsdaten nicht mehr senden",
            .Description = "Marketing- und Nutzungsdaten werden nicht mehr an Amazon hochgeladen.",
            .Changes = {("secure", "usage_metrics_marketing_enabled", "0"), ("secure", "USAGE_METRICS_UPLOAD_ENABLED", "0")}},
        New SettingTweak With {
            .Id = "locksearch", .Title = "Suche auf dem Sperrbildschirm aus",
            .Description = "Entfernt die Amazon-Suche vom Sperrbildschirm.",
            .Changes = {("secure", "search_on_lockscreen_settings", "0")}}
    }

    Public ReadOnly LocationTweak As New SettingTweak With {
        .Id = "location", .Title = "Standortdienste komplett aus",
        .Description = "Spart Akku. Apps mit Standort (z. B. Karten) funktionieren dann nicht.",
        .Changes = {("global", "location_global_kill_switch", "1")}}
End Module

''' <summary>Werbeblocker-DNS-Server (Private DNS / DNS-over-TLS).</summary>
Public Class DnsOption
    Public Property Title As String
    Public Property Host As String
    Public Property NeedsInput As Boolean
    Public Property Hint As String

    Public Overrides Function ToString() As String
        Return Title
    End Function
End Class

Public Module DnsOptions
    Public ReadOnly All As New List(Of DnsOption) From {
        New DnsOption With {.Title = "AdGuard DNS – Werbung + Tracker (empfohlen)", .Host = "dns.adguard-dns.com", .Hint = "Blockt Werbung, Tracker und die Amazon-Werbeserver in allen Apps."},
        New DnsOption With {.Title = "AdGuard Familie – Werbung + Erwachseneninhalte", .Host = "family.adguard-dns.com", .Hint = "Wie AdGuard, zusätzlich Kinderschutz und sichere Suche."},
        New DnsOption With {.Title = "Mullvad Adblock – Werbung + Tracker", .Host = "adblock.dns.mullvad.net", .Hint = "Werbefilter von Mullvad, ohne Konto."},
        New DnsOption With {.Title = "Mullvad Base – Werbung + Tracker + Malware", .Host = "base.dns.mullvad.net", .Hint = "Zusätzlich Schutz vor Schadseiten."},
        New DnsOption With {.Title = "NextDNS – eigene Konfiguration (z. B. HaGeZi-Listen)", .Host = "{id}.dns.nextdns.io", .NeedsInput = True, .Hint = "Gib deine NextDNS-ID ein (z. B. abc123). In NextDNS kannst du HaGeZi-Listen auswählen."},
        New DnsOption With {.Title = "Eigener DNS-over-TLS-Server", .Host = "", .NeedsInput = True, .Hint = "Hostname deines eigenen Servers, z. B. dns.example.de"}
    }

    ''' <summary>Domains zum Testen: Werbe-/Tracking-Server (inkl. Amazon) und eine normale Domain.</summary>
    Public ReadOnly AdTestDomains As String() = {"aax-eu.amazon-adsystem.com", "mads.amazon-adsystem.com", "pagead2.googlesyndication.com", "device-metrics-us.amazon.com"}
    Public Const ControlDomain As String = "amazon.de"
End Module
