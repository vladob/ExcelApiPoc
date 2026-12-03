Attribute VB_Name = "IfoSoftWorkflow"
Option Explicit

' Import this module into a COPY of the existing converter workbook.
' v3: replace the old IfoSoftWorkflow module, install the supplied queries once.
' Run SetupAndExportIfoSoft for Gelnica or SIMOP; never use the legacy RefreshAndExportIfoSoft.

Private Function SettingsTable() As ListObject
    Dim ws As Worksheet, lo As ListObject
    For Each ws In ThisWorkbook.Worksheets
        For Each lo In ws.ListObjects
            If lo.name = "IfoSoftSettings" Then Set SettingsTable = lo: Exit Function
        Next lo
    Next ws
End Function

Private Sub EnsureSettings()
    Dim ws As Worksheet, lo As ListObject, keys As Variant, i As Long
    Set lo = SettingsTable()
    If Not lo Is Nothing Then
        AddNewSettings
        Exit Sub
    End If
    On Error Resume Next
    Set ws = ThisWorkbook.Worksheets("IfoSoft Settings")
    On Error GoTo 0
    If Not ws Is Nothing Then Err.Raise vbObjectError + 10, , "Sheet 'IfoSoft Settings' already exists without the settings table. Rename that sheet first."
    Set ws = ThisWorkbook.Worksheets.Add(After:=ThisWorkbook.Worksheets(ThisWorkbook.Worksheets.Count))
    ws.name = "IfoSoft Settings"
    ws.Range("A1").Value2 = "Setting": ws.Range("B1").Value2 = "Value"
    keys = Array("GLPath", "GLSheet", "AJPath", "AJSheet", "ICO", "Company", "FiscalYear", "OutputFolder")
    ws.Range("B2:B9").NumberFormat = "@"
    For i = 0 To UBound(keys): ws.Cells(i + 2, 1).Value2 = keys(i): Next i
    Set lo = ws.ListObjects.Add(xlSrcRange, ws.Range("A1:B9"), , xlYes)
    lo.name = "IfoSoftSettings"
    ws.Columns("A").ColumnWidth = 24: ws.Columns("B").ColumnWidth = 85
    AddNewSettings
End Sub

Private Function Setting(ByVal key As String) As String
    Dim lo As ListObject, i As Long
    Set lo = SettingsTable()
    If lo Is Nothing Then Exit Function
    For i = 1 To lo.ListRows.Count
        If CStr(lo.DataBodyRange.Cells(i, 1).Value2) = key Then
            Setting = CStr(lo.DataBodyRange.Cells(i, 2).Value2): Exit Function
        End If
    Next i
End Function

Private Sub PutSetting(ByVal key As String, ByVal value As String)
    Dim lo As ListObject, i As Long
    Set lo = SettingsTable()
    For i = 1 To lo.ListRows.Count
        If CStr(lo.DataBodyRange.Cells(i, 1).Value2) = key Then
            lo.DataBodyRange.Cells(i, 2).NumberFormat = "@"
            lo.DataBodyRange.Cells(i, 2).Value2 = value: Exit Sub
        End If
    Next i
    With lo.ListRows.Add.Range
        .Cells(1, 1).Value2 = key
        .Cells(1, 2).NumberFormat = "@"
        .Cells(1, 2).Value2 = value
    End With
End Sub

Private Function PickFolder(ByVal title As String) As String
    With Application.FileDialog(4)
        .title = title
        If .Show = -1 Then PickFolder = .SelectedItems(1)
    End With
End Function

Private Function PickExcel(ByVal title As String) As String
    With Application.FileDialog(3)
        .title = title: .AllowMultiSelect = False
        .Filters.Clear: .Filters.Add "Excel workbooks", "*.xlsx;*.xlsm;*.xlsb;*.xls"
        If .Show = -1 Then PickExcel = .SelectedItems(1)
    End With
End Function

Private Function AskText(ByVal title As String, ByVal prompt As String, ByVal previous As String, ByRef result As String) As Boolean
    Dim answer As Variant
    Do
        answer = Application.InputBox(prompt, title, previous, Type:=2)
        If VarType(answer) = vbBoolean Then Exit Function
        result = Trim$(CStr(answer))
        If Len(result) > 0 Then AskText = True: Exit Function
        MsgBox "Enter a value or press Cancel.", vbExclamation
    Loop
End Function

Private Function PickSheet(ByVal path As String, ByVal previous As String) As String
    Dim wb As Workbook, existing As Workbook, opened As Boolean
    Dim oldSecurity As Long, oldEvents As Boolean, i As Long, prompt As String, a As Variant
    Dim errText As String
    oldSecurity = Application.AutomationSecurity: oldEvents = Application.EnableEvents
    On Error GoTo Failed
    If StrComp(path, ThisWorkbook.FullName, vbTextCompare) = 0 Then Err.Raise vbObjectError + 12, , "Select a source workbook, not the converter."
    For Each existing In Application.Workbooks
        If StrComp(existing.FullName, path, vbTextCompare) = 0 Then Set wb = existing: Exit For
    Next existing
    If wb Is Nothing Then
        Application.AutomationSecurity = 3 ' Disable macros in source workbooks.
        Application.EnableEvents = False
        Set wb = Application.Workbooks.Open(Filename:=path, UpdateLinks:=0, ReadOnly:=True, AddToMru:=False)
        opened = True
    Else
        If Not wb.Saved Then Err.Raise vbObjectError + 13, , "Save the source workbook first. Power Query reads its saved file."
    End If
    If wb.Worksheets.Count = 1 Then
        PickSheet = wb.Worksheets(1).name
    Else
        prompt = "Enter the worksheet name exactly as shown:" & vbCrLf
        For i = 1 To wb.Worksheets.Count
            If Len(prompt) + Len(wb.Worksheets(i).name) > 210 Then
                prompt = prompt & vbCrLf & "(More sheets exist; type the exact name.)": Exit For
            End If
            prompt = prompt & vbCrLf & wb.Worksheets(i).name
        Next i
        Do
            a = Application.InputBox(prompt, "Source worksheet", previous, Type:=2)
            If VarType(a) = vbBoolean Then Exit Do
            For i = 1 To wb.Worksheets.Count
                If StrComp(CStr(a), wb.Worksheets(i).name, vbTextCompare) = 0 Then PickSheet = wb.Worksheets(i).name: Exit For
            Next i
            If Len(PickSheet) > 0 Then Exit Do
            MsgBox "Worksheet not found. Enter its exact name.", vbExclamation
        Loop
    End If
CleanUp:
    If opened Then wb.Close SaveChanges:=False
    Application.AutomationSecurity = oldSecurity: Application.EnableEvents = oldEvents
    If Len(errText) > 0 Then Err.Raise vbObjectError + 14, , errText
    Exit Function
Failed:
    errText = Err.Description: Resume CleanUp
End Function

Private Function ReadUTF8(ByVal path As String) As String
    Dim s As Object
    Set s = CreateObject("ADODB.Stream")
    s.Type = 2: s.Charset = "utf-8": s.Open: s.LoadFromFile path
    ReadUTF8 = s.ReadText: s.Close
End Function

Public Sub InstallIfoSoftQueries()
    Dim folder As String, names As Variant, formulas(0 To 8) As String
    Dim i As Long, q As Object, backups(0 To 8) As String, existed(0 To 8) As Boolean
    Dim changed As Long, message As String, lo As ListObject, backupPath As String
    On Error GoTo Failed
    Set lo = PackageTable()
    If lo Is Nothing Then Err.Raise vbObjectError + 15, , "Use the existing converter with its ConversionPackage table."
    If ThisWorkbook.path = "" Then Err.Raise vbObjectError + 16, , "Save a COPY of the converter as .xlsm first."
    folder = PickFolder("Select the extracted v3 folder containing the nine .pq files")
    If folder = "" Then Exit Sub
    names = Array("ConversionSettings", "HK2025E", "DUP2025E", "GelnicaPackage", _
        "SIMOP_AJ", "SIMOP_GL", "SimopPackage", "ReconciliationReport", "ConversionPackage")
    For i = 0 To 8
        formulas(i) = ReadUTF8(folder & Application.PathSeparator & names(i) & ".pq")
        If Len(Trim$(formulas(i))) = 0 Then Err.Raise vbObjectError + 16, , "Empty query file."
        Set q = Nothing
        On Error Resume Next
        Set q = ThisWorkbook.Queries(names(i))
        On Error GoTo Failed
        If Not q Is Nothing Then existed(i) = True: backups(i) = q.formula
    Next i
    backupPath = ThisWorkbook.path & Application.PathSeparator & "Before_v3_" & _
        Format$(Now, "yyyymmdd_hhnnss") & "_" & ThisWorkbook.name
    If Len(Dir$(backupPath)) > 0 Then Err.Raise vbObjectError + 17, , "Backup already exists; retry in a moment."
    ThisWorkbook.SaveCopyAs backupPath
    EnsureSettings
    For i = 0 To 8
        If existed(i) Then
            ThisWorkbook.Queries(names(i)).formula = formulas(i)
        Else
            ThisWorkbook.Queries.Add name:=names(i), formula:=formulas(i)
        End If
        changed = i + 1
    Next i
    MsgBox "v3 installed. Backup: " & backupPath & vbCrLf & _
        "Save as .xlsm. Run SetupAndExportIfoSoft. Choose the correct input format." & vbCrLf & _
        "Do not use Refresh All or the old RefreshAndExportIfoSoft macro.", vbInformation
    Exit Sub
Failed:
    message = Err.Description
    On Error Resume Next
    For i = changed - 1 To 0 Step -1
        If existed(i) Then
            ThisWorkbook.Queries(names(i)).formula = backups(i)
        Else
            ThisWorkbook.Queries(names(i)).Delete
        End If
    Next i
    On Error GoTo 0
    MsgBox "Installation stopped: " & message, vbExclamation
End Sub

Public Sub SetupAndExportIfoSoft()
    Dim gl As String, aj As String, gs As String, js As String
    Dim ico As String, company As String, fy As String, folder As String
    Dim mode As String, ps As String, pe As String, pc As String, previousMode As String
    Dim startDate As Date, endDate As Date
    On Error GoTo Failed
    EnsureSettings
    previousMode = Setting("InputFormat")
    Do
        If Not AskText("Input format", "Enter Gelnica or SIMOP:", previousMode, mode) Then Exit Sub
        If UCase$(mode) = "GELNICA" Then mode = "Gelnica": Exit Do
        If UCase$(mode) = "SIMOP" Then mode = "SIMOP": Exit Do
        MsgBox "Choose Gelnica or SIMOP.", vbExclamation
    Loop
    gl = PickExcel("Select GENERAL LEDGER Excel file")
    If gl = "" Then Exit Sub
    gs = PickSheet(gl, Setting("GLSheet")): If gs = "" Then Exit Sub
    aj = PickExcel("Select ACCOUNTING JOURNAL Excel file")
    If aj = "" Then Exit Sub
    js = PickSheet(aj, Setting("AJSheet")): If js = "" Then Exit Sub
    Do
        If Not AskText("Client ICO", "Enter the eight-digit ICO, including leading zeros:", Setting("ICO"), ico) Then Exit Sub
        If ico Like "########" Then Exit Do
        MsgBox "ICO must contain exactly eight digits.", vbExclamation
    Loop
    If Not AskText("Client name", "Enter the client name:", Setting("Company"), company) Then Exit Sub
    Do
        If Not AskText("Fiscal year", "Enter the fiscal-year label for filenames (for Oct 2025-Sep 2026 use 2026):", Setting("FiscalYear"), fy) Then Exit Sub
        If fy Like "####" Then
            If CLng(fy) >= 1900 And CLng(fy) <= 9998 Then Exit Do
        End If
        MsgBox "Enter a year from 1900 to 9998.", vbExclamation
    Loop
    If mode = "Gelnica" Then
        ps = fy & "-01-01": pe = fy & "-12-31": pc = "FALSE"
    Else
        ps = Setting("PeriodStart"): pe = Setting("PeriodEnd")
        If previousMode <> mode Or ps = "" Then ps = CStr(CLng(fy) - 1) & "-10-01"
        If previousMode <> mode Or pe = "" Then pe = fy & "-09-30"
        Do
            If Not AskText("Period start", "Start date (yyyy-mm-dd):", ps, ps) Then Exit Sub
            startDate = ParseISO(ps)
            If Not AskText("Period end", "End date (yyyy-mm-dd):", pe, pe) Then Exit Sub
            endDate = ParseISO(pe)
            If endDate >= startDate And Year(endDate) = CLng(fy) Then Exit Do
            MsgBox "End date must not precede start date and its year must equal FiscalYear.", vbExclamation
        Loop
        pc = Setting("CorrectPCAccount")
        Do
            If Not AskText("Account correction", _
                "Correct GL account 22400 to 022400? TRUE or FALSE. This is recorded in the report.", pc, pc) Then Exit Sub
            pc = UCase$(pc)
            If pc = "TRUE" Or pc = "FALSE" Then Exit Do
        Loop
    End If
    folder = PickFolder("Select an empty output folder for the CSV files")
    If folder = "" Then Exit Sub
    ' Apply settings only after the user completes all dialogs.
    PutSetting "GLPath", gl: PutSetting "GLSheet", gs
    PutSetting "AJPath", aj: PutSetting "AJSheet", js
    PutSetting "ICO", ico: PutSetting "Company", company
    PutSetting "FiscalYear", fy: PutSetting "OutputFolder", folder
    PutSetting "InputFormat", mode: PutSetting "PeriodStart", ps: PutSetting "PeriodEnd", pe
    PutSetting "CorrectPCAccount", pc
    ExportConfigured
    Exit Sub
Failed:
    MsgBox "Setup stopped: " & Err.Description, vbExclamation
End Sub

Private Function PackageTable() As ListObject
    Dim ws As Worksheet, lo As ListObject
    For Each ws In ThisWorkbook.Worksheets
        For Each lo In ws.ListObjects
            If lo.name = "ConversionPackage" Then Set PackageTable = lo: Exit Function
        Next lo
    Next ws
End Function

Private Sub ExportConfigured()
    Dim lo As ListObject, data As Variant, i As Long, name As Variant
    Dim streams As Object, counts As Object, originals As Object, s As Object, fso As Object
    Dim folder As String, text As String, cFile As Long, cLine As Long, cText As Long
    Dim written As Long, message As String, expected As Long, differenceCount As Long
    On Error GoTo Failed
    Set lo = PackageTable()
    If lo Is Nothing Then Err.Raise vbObjectError + 20, , "ConversionPackage table is missing."
    folder = Setting("OutputFolder")
    Set fso = CreateObject("Scripting.FileSystemObject")
    If Not fso.FolderExists(folder) Then Err.Raise vbObjectError + 21, , "Output folder does not exist."
    ApplyLiteralSettings
    Application.StatusBar = "Refreshing and validating conversion..."
    If Not lo.QueryTable.Refresh(BackgroundQuery:=False) Then Err.Raise vbObjectError + 22, , "Refresh was cancelled."
    If lo.DataBodyRange Is Nothing Then Err.Raise vbObjectError + 23, , "No conversion data returned."
    data = lo.DataBodyRange.Value2
    cFile = lo.ListColumns("FileName").Index: cLine = lo.ListColumns("LineNo").Index: cText = lo.ListColumns("CsvLine").Index
    Set streams = CreateObject("Scripting.Dictionary")
    Set counts = CreateObject("Scripting.Dictionary")
    Set originals = CreateObject("Scripting.Dictionary")
    For i = 1 To UBound(data, 1)
        If IsError(data(i, cFile)) Or IsError(data(i, cLine)) Or IsError(data(i, cText)) Then Err.Raise vbObjectError + 24, , "Query returned an error cell."
        name = CStr(data(i, cFile))
        If Len(name) = 0 Or fso.GetFileName(name) <> name Or InStr(name, ":") > 0 Then Err.Raise vbObjectError + 25, , "Invalid output filename."
        If Not streams.Exists(name) Then
            If fso.FileExists(fso.BuildPath(folder, name)) Then Err.Raise vbObjectError + 26, , "File exists: " & name & ". Select a new output folder."
            Set s = CreateObject("ADODB.Stream")
            
            s.Type = 2
            If Setting("InputFormat") = "SIMOP" Then
                s.Charset = "utf-8"
            Else
                s.Charset = "windows-1250"
            End If
            s.Open
            
            streams.Add name, s: counts.Add name, 0&
            ' Separate Unicode stream allows an encoding round-trip check before saving.
            Set s = CreateObject("ADODB.Stream")
            s.Type = 2: s.Charset = "utf-8": s.Open
            originals.Add name, s
        End If
        counts(name) = counts(name) + 1
        If CLng(data(i, cLine)) <> counts(name) Then Err.Raise vbObjectError + 27, , "CSV rows are out of order."
        text = CStr(data(i, cText)) & vbCrLf
        Set s = streams(name): s.WriteText text
        Set s = originals(name): s.WriteText text
    Next i
    expected = 3
    If Setting("InputFormat") = "SIMOP" Then expected = 6
    If streams.Count <> expected Then Err.Raise vbObjectError + 28, , "Unexpected number of output files."
    RefreshExistingReportIfGelnica
    If Setting("InputFormat") = "SIMOP" Then
        RefreshReconciliationReport
        For i = 1 To UBound(data, 1)
            If Left$(CStr(data(i, cFile)), 15) = "Reconciliation_" And CLng(data(i, cLine)) > 1 Then
                text = CStr(data(i, cText))
                If Right$(text, 7) <> Chr$(34) & "MATCH" & Chr$(34) Then differenceCount = differenceCount + 1
            End If
        Next i
    End If
    ' Check all files before saving the first one.
    For Each name In streams.keys
        Set s = originals(name): s.Position = 0: text = s.ReadText
        Set s = streams(name): s.Position = 0
        If StrComp(s.ReadText, text, vbBinaryCompare) <> 0 Then Err.Raise vbObjectError + 29, , "Text cannot be represented in " & s.Charset & ": " & name
    Next name
    For Each name In streams.keys
        Set s = streams(name): s.SaveToFile fso.BuildPath(folder, name), 1
        written = written + 1
    Next name
    message = "Exported " & CStr(streams.Count) & " CSV files to " & folder
    If Setting("InputFormat") = "SIMOP" Then
        message = message & vbCrLf & "Accounts with differences: " & CStr(differenceCount) & _
            ". See the Reconciliation Report worksheet and CSV." & vbCrLf & _
            "No AJ documents were removed. Confirm fiscal-period support in the receiving add-in."
    End If
CleanUp:
    On Error Resume Next
    If Not streams Is Nothing Then
        For Each name In streams.keys: Set s = streams(name): s.Close: Next name
    End If
    If Not originals Is Nothing Then
        For Each name In originals.keys: Set s = originals(name): s.Close: Next name
    End If
    Application.StatusBar = False
    On Error GoTo 0
    MsgBox message, vbInformation
    Exit Sub
Failed:
    message = "Export stopped: " & Err.Description
    If written > 0 Then message = message & vbCrLf & "Some files were already saved. Use a new output folder for the next attempt."
    Resume CleanUp
End Sub

' v2: VBA reads the settings table; external-source queries receive M literals.
Private Function MText(ByVal value As String) As String
    value = Replace(value, "#", "#(#)")
    value = Replace(value, Chr$(34), Chr$(34) & Chr$(34))
    value = Replace(value, vbCr, "#(cr)")
    value = Replace(value, vbLf, "#(lf)")
    value = Replace(value, vbTab, "#(tab)")
    MText = Chr$(34) & value & Chr$(34)
End Function

Private Function LiteralSource(ByVal formula As String, ByVal path As String, ByVal sheet As String) As String
    Dim lines As Variant, i As Long, t As String, eq As Long
    Dim sources As Long, navigations As Long
    lines = Split(Replace(formula, vbCrLf, vbLf), vbLf)
    For i = LBound(lines) To UBound(lines)
        t = Trim$(lines(i))
        If Left$(t, 8) = "Source =" Then
            lines(i) = "    Source = Excel.Workbook(File.Contents(" & MText(path) & "), null, true),"
            sources = sources + 1
        ElseIf InStr(t, "_Sheet = Source{") > 0 Then
            eq = InStr(lines(i), "=")
            lines(i) = Left$(lines(i), eq) & " Source{[Item=" & MText(sheet) & ",Kind=""Sheet""]}[Data],"
            navigations = navigations + 1
        End If
    Next i
    If sources <> 1 Or navigations <> 1 Then Err.Raise vbObjectError + 40, , "Unexpected source query structure. Install the supplied v3 queries."
    LiteralSource = Join(lines, vbCrLf)
End Function

Private Sub ApplyLiteralSettings()
    Dim glFormula As String, ajFormula As String, configFormula As String
    Dim ico As String, fy As String, company As String, key As Variant, mode As String
    Dim names As Variant, old(0 To 2) As String, changed As Long, i As Long, message As String
    Dim ps As Date, pe As Date, correction As String
    On Error GoTo Failed
    EnsureSettings
    For Each key In Array("GLPath", "GLSheet", "AJPath", "AJSheet", "ICO", "Company", "FiscalYear", "InputFormat")
        If Len(Setting(CStr(key))) = 0 Then Err.Raise vbObjectError + 41, , "Missing setting: " & CStr(key)
    Next key
    ico = Setting("ICO"): fy = Setting("FiscalYear"): company = Setting("Company")
    If Not ico Like "########" Then Err.Raise vbObjectError + 42, , "ICO must contain eight digits."
    If Not fy Like "####" Then Err.Raise vbObjectError + 43, , "Fiscal year must contain four digits."
    If CLng(fy) < 1900 Or CLng(fy) > 9998 Then Err.Raise vbObjectError + 44, , "Invalid fiscal year (1900-9998)."
    mode = Setting("InputFormat")
    If mode = "Gelnica" Then
        names = Array("HK2025E", "DUP2025E", "ConversionSettings")
        ps = DateSerial(CLng(fy), 1, 1): pe = DateSerial(CLng(fy), 12, 31): correction = "false"
    ElseIf mode = "SIMOP" Then
        names = Array("SIMOP_GL", "SIMOP_AJ", "ConversionSettings")
        ps = ParseISO(Setting("PeriodStart")): pe = ParseISO(Setting("PeriodEnd"))
        correction = LCase$(Setting("CorrectPCAccount"))
        If correction <> "true" And correction <> "false" Then Err.Raise vbObjectError + 46, , "CorrectPCAccount must be TRUE or FALSE."
    Else
        Err.Raise vbObjectError + 47, , "InputFormat must be Gelnica or SIMOP."
    End If
    If pe < ps Then Err.Raise vbObjectError + 48, , "PeriodEnd precedes PeriodStart."
    If Year(pe) <> CLng(fy) Then Err.Raise vbObjectError + 52, , "FiscalYear must equal the year of PeriodEnd (for Oct 2025-Sep 2026 use 2026)."
    For i = 0 To 2: old(i) = ThisWorkbook.Queries(names(i)).formula: Next i
    glFormula = LiteralSource(old(0), Setting("GLPath"), Setting("GLSheet"))
    ajFormula = LiteralSource(old(1), Setting("AJPath"), Setting("AJSheet"))
    configFormula = "[ICO=" & MText(ico) & ", Company=" & MText(company) & ", FiscalYear=" & fy & _
        ", InputFormat=" & MText(mode) & ", PeriodStart=" & MDate(ps) & ", PeriodEnd=" & MDate(pe) & _
        ", CorrectPCAccount=" & correction & "]"
    ThisWorkbook.Queries(names(0)).formula = glFormula: changed = 1
    ThisWorkbook.Queries(names(1)).formula = ajFormula: changed = 2
    ThisWorkbook.Queries(names(2)).formula = configFormula: changed = 3
    Exit Sub
Failed:
    message = Err.Description
    On Error Resume Next
    For i = changed - 1 To 0 Step -1
        ThisWorkbook.Queries(names(i)).formula = old(i)
    Next i
    On Error GoTo 0
    Err.Raise vbObjectError + 45, , message
End Sub

Private Sub AddNewSettings()
    If Setting("InputFormat") = "" Then PutSetting "InputFormat", "Gelnica"
    If Setting("PeriodStart") = "" And Setting("FiscalYear") Like "####" Then PutSetting "PeriodStart", Setting("FiscalYear") & "-01-01"
    If Setting("PeriodEnd") = "" And Setting("FiscalYear") Like "####" Then PutSetting "PeriodEnd", Setting("FiscalYear") & "-12-31"
    If Setting("CorrectPCAccount") = "" Then PutSetting "CorrectPCAccount", "FALSE"
End Sub

Private Function ParseISO(ByVal value As String) As Date
    Dim d As Date
    If Not value Like "####-##-##" Then Err.Raise vbObjectError + 50, , "Date must be yyyy-mm-dd: " & value
    If CLng(Left$(value, 4)) < 1900 Or CLng(Left$(value, 4)) > 9998 Then Err.Raise vbObjectError + 50, , "Invalid date year."
    d = DateSerial(CInt(Left$(value, 4)), CInt(Mid$(value, 6, 2)), CInt(Right$(value, 2)))
    If Format$(d, "yyyy-mm-dd") <> value Then Err.Raise vbObjectError + 51, , "Invalid date: " & value
    ParseISO = d
End Function

Private Function MDate(ByVal value As Date) As String
    MDate = "#date(" & CStr(Year(value)) & "," & CStr(Month(value)) & "," & CStr(Day(value)) & ")"
End Function

Private Sub RefreshExistingReportIfGelnica()
    Dim ws As Worksheet, lo As ListObject
    If Setting("InputFormat") <> "Gelnica" Then Exit Sub
    For Each ws In ThisWorkbook.Worksheets
        For Each lo In ws.ListObjects
            If lo.name = "IfoSoftReconciliation" Then
                RefreshReconciliationReport
                Exit Sub
            End If
        Next lo
    Next ws
End Sub

Private Sub RefreshReconciliationReport()
    Dim ws As Worksheet, lo As ListObject, candidate As ListObject
    For Each ws In ThisWorkbook.Worksheets
        For Each candidate In ws.ListObjects
            If candidate.name = "IfoSoftReconciliation" Then Set lo = candidate: Exit For
        Next candidate
        If Not lo Is Nothing Then Exit For
    Next ws
    If lo Is Nothing Then
        Set ws = ThisWorkbook.Worksheets.Add(After:=ThisWorkbook.Worksheets(ThisWorkbook.Worksheets.Count))
        ws.name = "Reconciliation Report"
        Set lo = ws.ListObjects.Add(SourceType:=0, Source:=Array( _
            "OLEDB;Provider=Microsoft.Mashup.OleDb.1;Data Source=$Workbook$;Location=ReconciliationReport;Extended Properties=" & Chr$(34) & Chr$(34)), _
            Destination:=ws.Range("A1"))
        lo.name = "IfoSoftReconciliation"
        With lo.QueryTable
            .CommandType = xlCmdSql
            .CommandText = Array("SELECT * FROM [ReconciliationReport]")
            .BackgroundQuery = False
        End With
    End If
    If Not lo.DataBodyRange Is Nothing Then lo.DataBodyRange.ClearContents
    If Not lo.QueryTable.Refresh(BackgroundQuery:=False) Then Err.Raise vbObjectError + 52, , "Reconciliation refresh cancelled."
    lo.Range.EntireColumn.ColumnWidth = 18
    lo.HeaderRowRange.WrapText = True
    lo.HeaderRowRange.RowHeight = 32
    lo.Range.Columns(2).ColumnWidth = 45
End Sub

Public Sub ExportUsingSavedSettings()
    ' Useful after replacing v1: reuse the settings already entered.
    ExportConfigured
End Sub
