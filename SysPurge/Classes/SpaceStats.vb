'--------------------------------------------------------------------------------------------------
' SysPurge: SpaceStats.vb - disk space freed in this session (starts at 0, nothing is stored)
'    © 2026 Remus Rigo
'       v1.1.20261130
'
'    Add is called from the clean's background threads after each row (any page).
'    Changed is raised once per clean run (NotifyChanged, when the run has completed).
'--------------------------------------------------------------------------------------------------

Friend NotInheritable Class SpaceStats

   Private Sub New()
   End Sub

   Private Shared ReadOnly sync As New Object()
   Private Shared _session As Long

   ''' <summary>Raised by NotifyChanged, once a clean run has completed (on the UI thread).</summary>
   Public Shared Event Changed()

   ''' <summary>Bytes freed since SysPurge started.</summary>
   Public Shared ReadOnly Property SessionBytes As Long
      Get
         SyncLock sync
            Return _session
         End SyncLock
      End Get
   End Property

   ''' <summary>Counts freed bytes (doesn't raise Changed).</summary>
   Public Shared Sub Add(bytes As Long)
      If bytes <= 0 Then Return
      SyncLock sync
         _session += bytes
      End SyncLock
   End Sub

   ''' <summary>Tells the UI the total may have changed: call once, when a clean run has completed.</summary>
   Public Shared Sub NotifyChanged()
      RaiseEvent Changed()
   End Sub

End Class
