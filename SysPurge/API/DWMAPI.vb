'--------------------------------------------------------------------------------------------------
' DWMAPI.dll
'
'   © 2026 Remus Rigo
'      v1.0.20261130
'--------------------------------------------------------------------------------------------------

Imports System.Runtime.InteropServices
Imports System.Text

Namespace API
   Module DWMAPI

      <DllImport("dwmapi.dll")>
      Public Function DwmSetWindowAttribute(hwnd As IntPtr, attr As Integer, ByRef value As Integer, size As Integer) As Integer
      End Function

   End Module

End Namespace