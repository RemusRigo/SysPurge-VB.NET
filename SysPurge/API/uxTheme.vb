'--------------------------------------------------------------------------------------------------
' uxTheme.dll
'
'   © 2026 Remus Rigo
'      v1.0.20261130
'--------------------------------------------------------------------------------------------------

Imports System.Runtime.InteropServices
Imports System.Text

Namespace API
   Module uxTheme

      <DllImport("uxtheme.dll", CharSet:=CharSet.Unicode)>
      Public Function SetWindowTheme(hWnd As IntPtr, appName As String, idList As String) As Integer
      End Function

   End Module

End Namespace