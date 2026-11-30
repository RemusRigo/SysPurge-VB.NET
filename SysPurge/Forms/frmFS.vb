'--------------------------------------------------------------------------------------------------
' SysPurge: frmFS.vb - Clean File System
'    © 2026 Remus Rigo
'       v1.2.20261130
'--------------------------------------------------------------------------------------------------

Imports System.IO
Imports System.Threading
Imports Microsoft.Win32

Public Class frmFS

   Dim log As New Logger(appName)
   Dim cl As CleanerList

   '-----------------------------------------------------------------------------------------------
   ' Build Options
   Public Sub BuildOptions()
      Dim systemDrive As String = Environment.GetEnvironmentVariable("SystemDrive") & "\" ' c:\ (the variable itself is "C:", no backslash)
      Dim systemRoot As String = Environment.GetEnvironmentVariable("SystemRoot") ' c:\Windows
      Dim appData As String = Environment.GetEnvironmentVariable("AppData")
      Dim localAppData As String = Environment.GetEnvironmentVariable("LocalAppData")
      Dim programData As String = Environment.GetEnvironmentVariable("ProgramData")

      cl.Build(
         Sub()

            '-------------------------------------------------------------
            cl.AddGroup("Temporary/Junk files")

            cl.AddItem("User Temp folder", True,
               New CleanTarget(Environment.GetEnvironmentVariable("TEMP")),
               New CleanTarget(Path.Combine(localAppData, "Temp"))
               )

            cl.AddItem("System Temp folder", True, New CleanTarget(Path.Combine(systemRoot, "Temp")))

            ' Admin: C:\ProgramData\temp

            cl.AddItem("Log files", True,
               New CleanTarget(systemRoot, "*.log", False, False),
               New CleanTarget(Path.Combine(systemRoot, "Debug"), "*.log", True, False),
               New CleanTarget(Path.Combine(systemRoot, "Logs"), "*.log", True, False),
               New CleanTarget(Path.Combine(systemRoot, "Panther"), "*.log", True, False),
               New CleanTarget(Path.Combine(systemRoot, "System32\LogFiles"), "*.log", True, False))

            cl.AddItem("Crash dumps", True,
               New CleanTarget(Path.Combine(systemRoot, "Minidump"), "*.*"),
               New CleanTarget(systemRoot, "MEMORY.DMP", False, False)
               )

            If IsAppElevated() Then
               Dim prevWinDirs As String() = {Path.Combine(systemDrive, "Windows.old")}
               With cl.AddItem("Previous installation", True, prevWinDirs.Select(Function(d) New CleanTarget(d, includeParent:=True)).ToArray())
                  .BeforeClean = Sub() PrepareFolders(prevWinDirs)
               End With

               ' a separate variable: the lambdas capture the variable itself, not its value at this point
               Dim setupDirs As String() = {
                  Path.Combine(systemDrive, "$WINDOWS.~BT"),
                  Path.Combine(systemDrive, "$Windows.~WS")}
               With cl.AddItem("Upgrade/Setup folders", True, setupDirs.Select(Function(d) New CleanTarget(d, includeParent:=True)).ToArray())
                  .BeforeClean = Sub() PrepareFolders(setupDirs)
               End With
            End If

            '-------------------------------------------------------------
            cl.AddGroup("Windows FileSystem")

            cl.AddItem("Jump List", False,
               New CleanTarget(Path.Combine(appData, "Microsoft\Windows\Recent\AutomaticDestinations"), "*.automaticDestinations-ms", False, False),
               New CleanTarget(Path.Combine(appData, "Microsoft\Windows\Recent\CustomDestinations"), "*.customDestinations-ms", False, False))

            cl.AddItem("Prefetch files", True, New CleanTarget(Path.Combine(systemRoot, "Prefetch"), "*.pf", False, False))

            cl.AddItem("Recent Items", False,
               New CleanTarget(Path.Combine(appData, "Microsoft\Windows\Recent"), "*.*", False, False),
               New CleanTarget(RegReadSZ(Registry.CurrentUser, "Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders", "Recent"), "*.*", False, False))

            cl.AddCustomItem("Recycle Bin", False, AddressOf TaskEmptyRecycleBin, AddressOf GetRecycleBinSizeText)

            '-------------------------------------------------------------
            cl.AddGroup("Windows Error Reporting")

            cl.AddItem("Report Archive", True, New CleanTarget(Path.Combine(programData, "Microsoft\Windows\WER\ReportArchive"), "*.*", True, True))
            cl.AddItem("Report Queue", True, New CleanTarget(Path.Combine(programData, "Microsoft\Windows\WER\ReportQueue"), "*.*", True, True))
            cl.AddItem("Temp", True, New CleanTarget(Path.Combine(programData, "Microsoft\Windows\WER\Temp"), "*.*", True, True))

            '-------------------------------------------------------------
            cl.AddGroup("Services")

            ' Delivery Optimization
            If IsAppElevated() Then
               ' Only the services that were running get stopped, and only those are started again
               Dim stoppedServices As New List(Of String)
               With cl.AddItem("Delivery Optimization cache", False, New CleanTarget(Path.Combine(systemRoot, "Microsoft\Windows\DeliveryOptimization\Cache")))
                  .BeforeClean = Sub()
                                    stoppedServices = StopServices("dosvc")
                                    If stoppedServices.Count > 0 Then
                                       log.Msg.Info($"Delivery Optimization: stopped {String.Join(", ", stoppedServices)}")
                                       Thread.Sleep(5000)     ' let the services release their files
                                    End If
                                 End Sub
                  .AfterClean = Sub()
                                   If stoppedServices.Count = 0 Then Return
                                   StartServices(stoppedServices)
                                   log.Msg.Info($"Delivery Optimization: restarted {String.Join(", ", stoppedServices.AsEnumerable().Reverse())}")
                                   stoppedServices = New List(Of String)
                                End Sub
               End With
            End If

            ' Windows Update
            If IsAppElevated() Then
               ' Only the services that were running get stopped, and only those are started again
               Dim stoppedServices As New List(Of String)
               With cl.AddItem("Windows Update cache", False,
                     New CleanTarget(Path.Combine(systemRoot, "SoftwareDistribution\Download")),
                     New CleanTarget(Path.Combine(systemRoot, "SoftwareDistribution\DataStore")))
                  .BeforeClean = Sub()
                                    stoppedServices = StopServices("wuauserv", "bits", "cryptsvc", "msiserver")
                                    If stoppedServices.Count > 0 Then
                                       log.Msg.Info($"Windows Update: stopped {String.Join(", ", stoppedServices)}")
                                       Thread.Sleep(5000)     ' let the services release their files
                                    End If
                                 End Sub
                  .AfterClean = Sub()
                                   If stoppedServices.Count = 0 Then Return
                                   StartServices(stoppedServices)
                                   log.Msg.Info($"Windows Update: restarted {String.Join(", ", stoppedServices.AsEnumerable().Reverse())}")
                                   stoppedServices = New List(Of String)
                                End Sub
               End With
            End If

         End Sub)
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' Prepare Folders: takes ownership / clears attributes so protected folders (Windows.old, ...) can be deleted
   Private Sub PrepareFolders(folders As String())
      For Each folder As String In folders
         If Not Directory.Exists(folder) Then Continue For
         Dim failed As Integer = PrepareTreeForDeletion(folder, Sub(p, ex) log.Msg.Warning($"{ex.Message} : {p}"))
         If failed > 0 Then log.Msg.Warning($"{Path.GetFileName(folder)}: {failed} item(s) could not be prepared for deletion")
      Next
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' frmFS: onLoad
   Private Sub frmFS_Load(sender As Object, e As EventArgs) Handles Me.Load
      Me.Text = appName & " " & appVersion & " " & appAuthor

      cl = New CleanerList(lvFS, log)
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
   ' frmFS: onClosing
   Private Sub frmFS_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
      cl?.CancelSizeScan()
   End Sub

End Class
