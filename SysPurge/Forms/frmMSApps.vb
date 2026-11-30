'--------------------------------------------------------------------------------------------------
' SysPurge: frmMSApps.vb - Clean Microsoft Apps
'    © 2026 Remus Rigo
'       v1.2.20261130
'--------------------------------------------------------------------------------------------------

Imports System.IO
Imports Microsoft.Win32

Public Class frmMSApps

   Dim log As New Logger(appName)
   Dim cl As CleanerList

   '-----------------------------------------------------------------------------------------------
   ' Build Options
   Public Sub BuildOptions()
      Dim appData As String = Environment.GetEnvironmentVariable("AppData")
      Dim localAppData As String = Environment.GetEnvironmentVariable("LocalAppData")
      Dim userProfile As String = Environment.GetEnvironmentVariable("UserProfile")
      Dim shellFolders As String = "Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders"

      cl.Build(
         Sub()
            '-------------------------------------------------------------
            cl.AddGroup(".NET")

            cl.AddItem("Telemetry data", True, New CleanTarget(Path.Combine(userProfile, ".dotnet\TelemetryStorageService"), "*.*", False, False))

            '-------------------------------------------------------------
            cl.AddGroup("Copilot")

            cl.AddItem("All data (Current User)", True, New CleanTarget(Path.Combine(userProfile, ".copilot"), "*.*", True, True, True))

            '-------------------------------------------------------------
            cl.AddGroup("EventViewer")

            ' Logs
            ' The EventLog service can't be stopped (the .evtx files stay locked), so clear each log through the Event Log API instead (same as "wevtutil cl").
            If IsAppElevated() Then
               cl.AddCustomItem("Logs", True, AddressOf TaskClearEventLogs, AddressOf CleanerList.GetEventLogsSize)
            End If

            '-------------------------------------------------------------
            cl.AddGroup("DirectX")

            cl.AddItem("DirectX Shader Cache", True, New CleanTarget(Path.Combine(localAppData, "Microsoft\DirectX Shader Cache"), "*.*", False, False))
            cl.AddItem("Direct3D Shader Cache", True, New CleanTarget(Path.Combine(localAppData, "Microsoft\D3DSCache"), "*.*", False, False))

            '-------------------------------------------------------------
            cl.AddGroup("Edge")

            cl.AddItem("Cache", True, New CleanTarget(Path.Combine(localAppData, "Microsoft\Edge\User Data\Default\Cache"), "*.*", False, False))

            '-------------------------------------------------------------
            cl.AddGroup("Internet Explorer")

            cl.AddItem("Cache", True,
               New CleanTarget(Path.Combine(localAppData, "Microsoft\Windows\INetCache\IE")),
               New CleanTarget(Path.Combine(localAppData, "Microsoft\Windows\WebCache")))

            cl.AddItem("Cookies", True,
               New CleanTarget(Path.Combine(localAppData, "Microsoft\Windows\INetCookies")),
               New CleanTarget(RegReadSZ(Registry.CurrentUser, shellFolders, "Cookies")))

            cl.AddItem("Temporary Internet Files", True,
               New CleanTarget(Path.Combine(localAppData, "Microsoft\Windows\INetCache")),
               New CleanTarget(Path.Combine(localAppData, "Microsoft\Windows\Temporary Internet Files")),
               New CleanTarget(Path.Combine(localAppData, "Temporary Internet Files")),
               New CleanTarget(Path.Combine(userProfile, "Local Settings\Temporary Internet Files")),
               New CleanTarget(RegReadSZ(Registry.CurrentUser, shellFolders, "Cache")))

            With cl.AddRegItem("Typed URLs", True, Registry.CurrentUser, "Software\Microsoft\Internet Explorer\TypedURLs")
               ' TypedURLsTime only holds timestamps for the TypedURLs entries: clear it silently, so the row shows the TypedURLs count
               .BeforeClean = Sub() RegDeleteAllValues(Registry.CurrentUser, "Software\Microsoft\Internet Explorer\TypedURLsTime", False)
            End With

            '-------------------------------------------------------------
            cl.AddGroup("Microsoft Management Console")

            cl.AddRegItem("Recent File List", True, Registry.CurrentUser, "Software\Microsoft\Microsoft Management Console\Recent File List")

            '-------------------------------------------------------------
            cl.AddGroup("OneDrive")

            If IsAppElevated() Then
               Dim oneDriveTmpPath As String = Path.Combine(Environment.GetEnvironmentVariable("SystemDrive") & "\", "OneDriveTemp")
               With cl.AddItem("Temp folder", True, New CleanTarget(oneDriveTmpPath, includeParent:=True))
                  .BeforeClean = Sub()
                                    If Not Directory.Exists(oneDriveTmpPath) Then Return
                                    If IsProcessRunning("OneDrive") Then KillProcessByName("OneDrive")
                                    If IsProcessRunning("FileCoAuth") Then KillProcessByName("FileCoAuth")
                                    TakeOwnership(oneDriveTmpPath)
                                    GrantFullControl(oneDriveTmpPath)
                                 End Sub
               End With
            End If

            '--------------------------------------------------------------
            cl.AddGroup("PowerShell")

            cl.AddItem("Console Host History", True,
               New CleanTarget(Path.Combine(appData, "Microsoft\Windows\PowerShell\PSReadLine"), "*.*", False, False),
               New CleanTarget(Path.Combine(appData, "Microsoft\PowerShell\PSReadLine"), "*.*", False, False))

            '--------------------------------------------------------------
            cl.AddGroup("Teams")

            ' Cache: web caches only. Sign-in (cookies), chats (IndexedDB) and settings are kept.
            Dim teamsTargets As New List(Of CleanTarget)

            ' classic Teams: %AppData%\Microsoft\Teams
            Dim teamsClassic As String = Path.Combine(appData, "Microsoft\Teams")
            For Each subFolder In {"Cache", "Code Cache", "GPUCache", "application cache\Cache", "blob_storage", "Service Worker\CacheStorage", "tmp"}
               teamsTargets.Add(New CleanTarget(Path.Combine(teamsClassic, subFolder)))
            Next

            ' new Teams: one WebView2 profile per account (WV2Profile_tfl = personal, WV2Profile_tfw = work/school)
            Dim teamsWebView As String = Path.Combine(localAppData, "Packages\MSTeams_8wekyb3d8bbwe\LocalCache\Microsoft\MSTeams\EBWebView")
            Try
               If Directory.Exists(teamsWebView) Then
                  For Each profile In Directory.GetDirectories(teamsWebView, "WV2Profile_*")
                     For Each subFolder In {"Cache", "Code Cache", "GPUCache", "Service Worker\CacheStorage", "Shared Dictionary"}
                        teamsTargets.Add(New CleanTarget(Path.Combine(profile, subFolder)))
                     Next
                  Next
               End If
            Catch ex As Exception
               log.Msg.Warning($"Teams: {ex.Message}")
            End Try

            With cl.AddItem("Cache", True, teamsTargets.ToArray())
               ' the cache files are locked while Teams runs (process names without ".exe")
               .BeforeClean = Sub()
                                 KillProcessByName("ms-teams")     ' new Teams
                                 KillProcessByName("Teams")        ' classic Teams
                              End Sub
            End With

            '--------------------------------------------------------------
            cl.AddGroup("Visual Studio")

            cl.AddItem("Telemetry data", True,
               New CleanTarget(Path.Combine(appData, "vstelemetry"), "*.*", False, False),
               New CleanTarget(Path.Combine(localAppData, "Temp\VSTelem"), "*.*", False, False),
               New CleanTarget(Path.Combine(Environment.GetEnvironmentVariable("ProgramData"), "vstelemetry"), "*.*", False, False))

            '--------------------------------------------------------------
            cl.AddGroup("Windows Media Player")

            cl.AddRegItem("Recent File List", True, Registry.CurrentUser, "Software\Microsoft\MediaPlayer\Player\RecentFileList")
            cl.AddRegItem("Recent URLs List", True, Registry.CurrentUser, "Software\Microsoft\MediaPlayer\Player\RecentURLList")
         End Sub)
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' frmMSApps: onLoad
   Private Sub frmMSApps_Load(sender As Object, e As EventArgs) Handles Me.Load
      cl = New CleanerList(lvMSApps, log)
      BuildOptions()
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' btnClean: onClick
   Private Async Sub btnClean_Click(sender As Object, e As EventArgs) Handles btnClean.Click
      btnClean.Enabled = False
      Try
         Await cl.RunAsync()
      Finally
         btnClean.Enabled = True
      End Try
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' frmMSApps: onClosing
   Private Sub frmMSApps_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
      cl?.CancelSizeScan()
   End Sub

End Class
