'--------------------------------------------------------------------------------------------------
' ListView Utility
'    © 2026 Remus Rigo
'       v1.0.20261120
'--------------------------------------------------------------------------------------------------

Imports SysPurge.API

Module modListView


   '-----------------------------------------------------------------------------------------------
   ' ResizeColumns: Adjusts the width of the ListView columns
   Public Sub ResizeListViewColumns(lv As ListView, Optional autoSizeAllCollumns As Boolean = False)
      Dim w As Integer

      ' Width -1 sizes a column to its values; Size and Deleted can then be narrower than their
      ' header text (e.g. "0 B"), so they never go below the header width
      lv.Columns(0).Width = -1
      If autoSizeAllCollumns Then
         For i = 1 To 2
            Dim col = lv.Columns(i)
            col.Width = -1
            Dim headerWidth = TextRenderer.MeasureText(col.Text, lv.Font).Width + 16   ' + header padding
            If col.Width < headerWidth Then col.Width = headerWidth
         Next
      End If

      ' Retrieve column widths via P/Invoke
      w = SendMessage(lv.Handle, LVM_GETCOLUMNWIDTH, New IntPtr(0), IntPtr.Zero).ToInt32()
      w += SendMessage(lv.Handle, LVM_GETCOLUMNWIDTH, New IntPtr(1), IntPtr.Zero).ToInt32()
      w += SendMessage(lv.Handle, LVM_GETCOLUMNWIDTH, New IntPtr(2), IntPtr.Zero).ToInt32()

      ' Calculate and set the width of the last column for the progress bar
      lv.Columns(3).Width = lv.ClientSize.Width - w - GetSystemMetrics(SM_CXVSCROLL)
   End Sub

End Module
