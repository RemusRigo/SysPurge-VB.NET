'--------------------------------------------------------------------------------------------------
' SysPurge: frmApps.vb - Clean Known/Installed Applications
'    © 2026 Remus Rigo
'       v1.2.20261130
'--------------------------------------------------------------------------------------------------

Imports System.IO
Imports Microsoft.Win32

Public Class frmApps

   Dim log As New Logger(appName)
   Dim cl As CleanerList

   '-----------------------------------------------------------------------------------------------
   ' Build Options
   Public Sub BuildOptions()
      Dim SystemDrive As String = Environment.GetEnvironmentVariable("SystemDrive") ' c:\
      Dim appData As String = Environment.GetEnvironmentVariable("AppData")
      Dim localAppData As String = Environment.GetEnvironmentVariable("LocalAppData")
      Dim userProfile As String = Environment.GetEnvironmentVariable("USERPROFILE")

      ' SteamPath uses forward slashes (e.g. "c:/program files (x86)/steam"); empty if Steam isn't installed
      Dim steamPath As String = RegReadSZ(Registry.CurrentUser, "SOFTWARE\Valve\Steam", "SteamPath").Replace("/"c, "\"c)
      Dim steamDefault As String = Path.Combine(Environment.GetEnvironmentVariable("ProgramFiles(x86)"), "Steam")

      ' Steam sub-folder in the default install folder and in SteamPath (when set, so an empty value
      ' never turns into a relative path). Duplicates are removed by AddItem.
      Dim steamFolders = Function(subFolder As String) As CleanTarget()
                            Dim list As New List(Of CleanTarget) From {New CleanTarget(Path.Combine(steamDefault, subFolder))}
                            If steamPath <> "" Then list.Add(New CleanTarget(Path.Combine(steamPath, subFolder)))
                            Return list.ToArray()
                         End Function

      cl.Build(
         Sub()
            '-------------------------------------------------------------
            cl.AddGroup("Adobe")

            cl.AddRegItem("Adobe recent file history", True, Registry.CurrentUser, "Software\Adobe\MediaBrowser\MRU")

            '-------------------------------------------------------------
            cl.AddGroup("AMD")

            cl.AddItem("Temp install folder", True, New CleanTarget(Path.Combine(SystemDrive, "AMD"), "*.*", True, True, True))
            cl.AddItem("DirectX 9 Shader Cache", True, New CleanTarget(Path.Combine(localAppData, "AMD\DX9Cache"), "*.*", True, True, True))
            cl.AddItem("DirectX 10/11/12 Shader Cache", True, New CleanTarget(Path.Combine(localAppData, "AMD\DXCache"), "*.*", True, True, True))
            cl.AddItem("OpenGL Shader Cache", True, New CleanTarget(Path.Combine(localAppData, "AMD\GLCache"), "*.*", True, True, True))
            cl.AddItem("Vulkan Shader Cache", True, New CleanTarget(Path.Combine(localAppData, "AMD\VkCache"), "*.*", True, True, True))

            '-------------------------------------------------------------
            cl.AddGroup("AnythingLLM")

            cl.AddItem("Updater", True, New CleanTarget(Path.Combine(localAppData, "anythingllm-desktop-updater"), "*.*", True, True, True))

            '-------------------------------------------------------------
            cl.AddGroup("Claude")

            cl.AddItem("All data (Current User)", False,
               New CleanTarget(Path.Combine(userProfile, ".claude"), "*.*", True, True, True),
               New CleanTarget(userProfile, ".claude.json", False, False))
            cl.AddItem("Cache", True, New CleanTarget(Path.Combine(userProfile, ".claude\cache"), "*.*", True, True, True))
            cl.AddItem("History", False,
               New CleanTarget(Path.Combine(userProfile, ".claude\file-history"), "*.*", True, True, True),
               New CleanTarget(userProfile, ".claude\history.jsonl", False, False))

            '-------------------------------------------------------------
            cl.AddGroup("Google")

            cl.AddItem("Crash Reports", True, New CleanTarget(Path.Combine(localAppData, "Google\CrashReports"), "*.log", False, False))
            cl.AddItem("Software Reporter Tool logs", True, New CleanTarget(Path.Combine(localAppData, "Google\Software Reporter Tool"), "*.log", False, False))

            '-------------------------------------------------------------
            cl.AddGroup("Google Chrome")

            cl.AddItem("Cache", True, New CleanTarget(Path.Combine(localAppData, "Google\Chrome\User Data\Default\Cache"), "*.*", False, False))
            cl.AddItem("Crash Reports", True, New CleanTarget(Path.Combine(localAppData, "Google\Chrome\User Data\Crashpad\reports"), "*.log", False, False))

            '-------------------------------------------------------------
            cl.AddGroup("Llama")

            cl.AddItem("All data (Current User)", False, New CleanTarget(Path.Combine(userProfile, ".llamafile"), "*.*", True, True, True))

            '-------------------------------------------------------------
            cl.AddGroup("Media Player Classic")

            cl.AddRegItem("Recent File List", True, Registry.CurrentUser, "Software\Gabest\Media Player Classic\Recent File List")

            '-------------------------------------------------------------
            cl.AddGroup("NVIDIA")

            cl.AddItem("DirectX Shader Cache", True, New CleanTarget(Path.Combine(localAppData, "NVIDIA\DXCache"), "*.*", True, True, True))

            '-------------------------------------------------------------
            cl.AddGroup("Ollama")

            cl.AddItem("All data (Current User)", False, New CleanTarget(Path.Combine(userProfile, ".ollama"), "*.*", True, True, True))
            cl.AddItem("Cache", True, New CleanTarget(Path.Combine(userProfile, ".ollama\cache"), "*.*", True, True, True))

            '-------------------------------------------------------------
            cl.AddGroup("privacy.sexy")

            cl.AddItem("runs", True, New CleanTarget(Path.Combine(appData, "privacy.sexy\runs"), "*.*", False, False))
            cl.AddItem("logs", True, New CleanTarget(Path.Combine(appData, "privacy.sexy\logs"), "*.*", False, False))

            '-------------------------------------------------------------
            cl.AddGroup("Steam")

            cl.AddItem("appcache", True, steamFolders("appcache").Concat({New CleanTarget(Path.Combine(localAppData, "Steam\htmlcache"))}).ToArray())
            cl.AddItem("Dumps", True, steamFolders("Dumps"))
            cl.AddItem("Traces", True, steamFolders("Traces"))

            '-------------------------------------------------------------
            cl.AddGroup("Sun Java")

            cl.AddItem("cache", True, New CleanTarget(Path.Combine(appData, "Sun\Java\Deployment\cache"), "*.*", False, False))


         End Sub)
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' frmApps: onLoad
   Private Sub frmApps_Load(sender As Object, e As EventArgs) Handles Me.Load
      Me.Text = appName & " " & appVersion & " " & appAuthor

      cl = New CleanerList(lvApps, log)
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
   ' frmApps: onClosing
   Private Sub frmApps_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
      cl?.CancelSizeScan()
   End Sub

End Class
