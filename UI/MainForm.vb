Imports System.Drawing
Imports System.Windows.Forms

' 曲台帳画面(無料版・有料版共通)。
' 有料版はこのフォームを継承し、配信回記録タブ等を追加する。

Public Class MainForm
    Inherits Form

    Protected ReadOnly Ledger As New TrackLedger()
    Protected ReadOnly DemoMode As Boolean

    Private ReadOnly _grid As New DataGridView()
    Private ReadOnly _searchBox As New TextBox()
    Private ReadOnly _status As New Label()
    Private ReadOnly _creditBox As New TextBox()
    Private ReadOnly _warningBox As New TextBox()
    Private ReadOnly _includeOptional As New CheckBox()
    Private ReadOnly _undoButton As New Button()

    Private ReadOnly _titleBox As New TextBox()
    Private ReadOnly _authorBox As New TextBox()
    Private ReadOnly _sourceBox As New TextBox()
    Private ReadOnly _urlBox As New TextBox()
    Private ReadOnly _termsBox As New TextBox()
    Private ReadOnly _creditTextBox As New TextBox()
    Private ReadOnly _checkedBox As New TextBox()
    Private ReadOnly _notesBox As New TextBox()
    Private ReadOnly _commercialBox As New ComboBox()
    Private ReadOnly _creditReqBox As New ComboBox()
    Private ReadOnly _categoryBox As New ComboBox()

    ' プロジェクトタブ用
    Private ReadOnly _projectNameBox As New TextBox()
    Private ReadOnly _projectList As New CheckedListBox()
    Private ReadOnly _projectCreditBox As New TextBox()
    Private ReadOnly _projectIncludeOptional As New CheckBox()
    Private ReadOnly _projectListIds As New List(Of String)()
    Private _currentProject As CreditProject = Nothing

    Private _selectedId As String = ""

    Public Sub New()
        Me.New(False)
    End Sub

    Public Sub New(demo As Boolean)
        DemoMode = demo
        Text = $"配信BGMライセンス台帳 ({EditionGate.DisplayName})"
        Width = 1180
        Height = 760
        MinimumSize = New Size(980, 620)
        StartPosition = FormStartPosition.CenterScreen
        Font = New Font("Yu Gothic UI", 9.5F)

        Dim tabs As New TabControl With {.Dock = DockStyle.Fill}
        Dim ledgerTab As New TabPage("曲台帳")
        ledgerTab.Controls.Add(BuildLedgerPanel())
        tabs.TabPages.Add(ledgerTab)
        Dim projectTab As New TabPage("プロジェクト・クレジット")
        projectTab.Controls.Add(BuildProjectPanel())
        tabs.TabPages.Add(projectTab)
        Controls.Add(tabs)
        ' 有料版のタブ追加・初期化は、継承側のフィールド初期化が終わる
        ' Load イベントで行う(VBでは基底コンストラクタ時点で未初期化のため)。
        AddHandler Me.Load, Sub(s, e)
                                ' 表示後に先頭へ戻す(生成直後は末尾へスクロールするため)
                                If _creditBox.Text <> "" Then GenerateCredit()
                                RefreshWarnings()
                                InitProjectTab()
                                AddExtraTabs(tabs)
                                OnFormReady()
                            End Sub

        _status.Dock = DockStyle.Bottom
        _status.Height = 24
        _status.Text = "曲を登録して、クレジット文を生成できます。利用条件は配布元で確認して記録してください(要確認の曲は警告表示されます)。"
        Controls.Add(_status)

        If DemoMode Then
            Ledger.ReplaceAll(SampleData.CreateTracks())
            RefreshGrid()
            GenerateCredit()
            ShowStatus("サンプル(ダミー曲)を表示中です。保存はされません。")
        Else
            Try
                Ledger.ReplaceAll(LedgerStore.Load(LedgerStore.DefaultPath))
            Catch ex As Exception
                ShowStatus("台帳の読み込みに失敗しました: " & ex.Message)
            End Try
            RefreshGrid()
            If Ledger.Tracks.Count = 0 Then
                ShowStatus("まだ曲がありません。右側に入力して「曲を追加」、または「サンプル読込」で試せます。")
            End If
        End If
    End Sub

    ' 有料版でタブを追加するための拡張点(無料版では案内タブのみ)。
    Protected Overridable Sub AddExtraTabs(tabs As TabControl)
        Dim page As New TabPage("有料版の機能")
        Dim label As New Label With {
            .Dock = DockStyle.Fill,
            .Text = "有料版では次の機能が使えます。" & vbCrLf & vbCrLf &
                    "・配信回ごとの使用記録(いつ・どの配信で・どの曲を使ったか)" & vbCrLf &
                    "・条件チェック警告(商用不可・クレジット未掲載・未確認の検出)" & vbCrLf &
                    "・CSV入出力(曲台帳・配信回記録)" & vbCrLf &
                    "・レポート出力(配信ごとのクレジット文と警告一覧)" & vbCrLf &
                    "・エンディングロール文の書き出し(プロジェクトのクレジットを動画末尾用に整形)" & vbCrLf & vbCrLf &
                    "有料版はBOOTHで販売しています。無料版の台帳データはそのまま引き継げます。",
            .Padding = New Padding(16)}
        page.Controls.Add(label)
        tabs.TabPages.Add(page)
    End Sub

    Protected Overridable Sub OnFormReady()
    End Sub

    Private Function BuildLedgerPanel() As Control
        Dim root As New TableLayoutPanel With {
            .Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 2}
        root.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 58))
        root.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 42))
        root.RowStyles.Add(New RowStyle(SizeType.Percent, 62))
        root.RowStyles.Add(New RowStyle(SizeType.Percent, 38))

        ' 左上: 検索+一覧
        Dim leftTop As New Panel With {.Dock = DockStyle.Fill}
        Dim searchPanel As New FlowLayoutPanel With {
            .Dock = DockStyle.Top, .Height = 34, .WrapContents = False}
        searchPanel.Controls.Add(New Label With {.Text = "検索:", .AutoSize = True,
                                                 .Margin = New Padding(6, 8, 2, 0)})
        _searchBox.Width = 260
        AddHandler _searchBox.TextChanged, Sub(s, e) RefreshGrid()
        searchPanel.Controls.Add(_searchBox)
        Dim sampleButton = MakeButton("サンプル読込")
        AddHandler sampleButton.Click, AddressOf OnLoadSample
        searchPanel.Controls.Add(sampleButton)
        _grid.Dock = DockStyle.Fill
        _grid.ReadOnly = True
        _grid.AllowUserToAddRows = False
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect
        _grid.MultiSelect = False
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        _grid.Columns.Add("Title", "曲名")
        _grid.Columns.Add("Category", "カテゴリ")
        _grid.Columns.Add("Author", "作者")
        _grid.Columns.Add("Source", "配布元")
        _grid.Columns.Add("Commercial", "商用")
        _grid.Columns.Add("Credit", "クレジット")
        _grid.Columns.Add("Review", "状態")
        AddHandler _grid.SelectionChanged, AddressOf OnGridSelection
        leftTop.Controls.Add(_grid)
        leftTop.Controls.Add(searchPanel)
        root.Controls.Add(leftTop, 0, 0)

        ' 右上: 編集欄
        root.Controls.Add(BuildEditPanel(), 1, 0)

        ' 下: クレジット文+警告
        Dim bottom As New TableLayoutPanel With {
            .Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 2}
        bottom.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 58))
        bottom.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 42))
        bottom.RowStyles.Add(New RowStyle(SizeType.Absolute, 36))
        bottom.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        Dim creditButtons As New FlowLayoutPanel With {.Dock = DockStyle.Fill}
        Dim genButton = MakeButton("クレジット文を生成")
        AddHandler genButton.Click, Sub(s, e) GenerateCredit()
        creditButtons.Controls.Add(genButton)
        Dim copyButton = MakeButton("クレジット文をコピー")
        AddHandler copyButton.Click, AddressOf OnCopyCredit
        creditButtons.Controls.Add(copyButton)
        _includeOptional.Text = "クレジット任意の曲も含める"
        _includeOptional.AutoSize = True
        _includeOptional.Checked = True
        _includeOptional.Margin = New Padding(8, 7, 0, 0)
        creditButtons.Controls.Add(_includeOptional)
        bottom.Controls.Add(creditButtons, 0, 0)
        bottom.Controls.Add(New Label With {.Text = "要確認・警告(自動判定ではありません)",
                                            .Dock = DockStyle.Fill,
                                            .TextAlign = ContentAlignment.MiddleLeft}, 1, 0)
        _creditBox.Multiline = True
        _creditBox.ScrollBars = ScrollBars.Vertical
        _creditBox.Dock = DockStyle.Fill
        bottom.Controls.Add(_creditBox, 0, 1)
        _warningBox.Multiline = True
        _warningBox.ReadOnly = True
        _warningBox.ScrollBars = ScrollBars.Vertical
        _warningBox.Dock = DockStyle.Fill
        bottom.Controls.Add(_warningBox, 1, 1)
        root.Controls.Add(bottom, 0, 1)
        root.SetColumnSpan(bottom, 2)
        Return root
    End Function

    Private Function BuildEditPanel() As Control
        Dim panel As New TableLayoutPanel With {
            .Dock = DockStyle.Fill, .ColumnCount = 2, .Padding = New Padding(8)}
        panel.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 118))
        panel.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        Dim row = 0
        AddField(panel, row, "曲名*", _titleBox)
        AddField(panel, row, "作者", _authorBox)
        AddField(panel, row, "配布元", _sourceBox)
        AddField(panel, row, "配布元URL", _urlBox)
        _commercialBox.DropDownStyle = ComboBoxStyle.DropDownList
        _commercialBox.Items.AddRange(New Object() {"未確認", "商用可", "商用不可", "要確認"})
        _commercialBox.SelectedIndex = 0
        AddField(panel, row, "商用可否(記録)", _commercialBox)
        _creditReqBox.DropDownStyle = ComboBoxStyle.DropDownList
        _creditReqBox.Items.AddRange(New Object() {"未確認", "必須", "任意", "不要"})
        _creditReqBox.SelectedIndex = 0
        AddField(panel, row, "クレジット要否", _creditReqBox)
        _categoryBox.DropDownStyle = ComboBoxStyle.DropDownList
        _categoryBox.Items.AddRange(New Object() {"BGM", "効果音", "画像・動画素材", "フォント", "MOD", "その他"})
        _categoryBox.SelectedIndex = 0
        AddField(panel, row, "カテゴリ", _categoryBox)
        _termsBox.Multiline = True
        _termsBox.Height = 52
        AddField(panel, row, "利用条件メモ", _termsBox)
        AddField(panel, row, "指定クレジット文", _creditTextBox)
        AddField(panel, row, "確認日", _checkedBox)
        AddField(panel, row, "メモ", _notesBox)

        Dim buttons As New FlowLayoutPanel With {.Dock = DockStyle.Fill}
        Dim addButton = MakeButton("曲を追加")
        AddHandler addButton.Click, AddressOf OnAdd
        buttons.Controls.Add(addButton)
        Dim updateButton = MakeButton("選択を更新")
        AddHandler updateButton.Click, AddressOf OnUpdate
        buttons.Controls.Add(updateButton)
        Dim deleteButton = MakeButton("選択を削除")
        AddHandler deleteButton.Click, AddressOf OnDelete
        buttons.Controls.Add(deleteButton)
        _undoButton.Text = "元に戻す"
        _undoButton.AutoSize = True
        _undoButton.Enabled = False
        AddHandler _undoButton.Click, AddressOf OnUndo
        buttons.Controls.Add(_undoButton)
        Dim clearButton = MakeButton("入力をクリア")
        AddHandler clearButton.Click, Sub(s, e) ClearFields()
        buttons.Controls.Add(clearButton)
        panel.Controls.Add(buttons, 0, row)
        panel.SetColumnSpan(buttons, 2)
        Return panel
    End Function

    Private Shared Sub AddField(panel As TableLayoutPanel, ByRef row As Integer,
                                labelText As String, control As Control)
        panel.Controls.Add(New Label With {.Text = labelText, .AutoSize = True,
                                           .Margin = New Padding(0, 6, 4, 0)}, 0, row)
        control.Dock = DockStyle.Fill
        panel.Controls.Add(control, 1, row)
        row += 1
    End Sub

    Protected Shared Function MakeButton(text As String) As Button
        Return New Button With {.Text = text, .AutoSize = True,
                                .Margin = New Padding(3, 3, 3, 3)}
    End Function

    Protected Sub ShowStatus(text As String)
        _status.Text = text
    End Sub

    Protected Sub RefreshGrid()
        Dim selected = _selectedId
        _grid.Rows.Clear()
        For Each t In Ledger.Search(_searchBox.Text)
            Dim idx = _grid.Rows.Add(t.Title, TrackLabels.CategoryLabel(t.Category), t.Author, t.SourceName,
                TrackLabels.CommercialLabel(t.Commercial),
                TrackLabels.CreditLabel(t.Credit),
                If(t.NeedsReview, "要確認", "記録済み"))
            _grid.Rows(idx).Tag = t.Id
            If t.Id = selected Then _grid.Rows(idx).Selected = True
        Next
        RefreshWarnings()
        _undoButton.Enabled = Ledger.CanUndoRemove
        RefreshProjectList()
    End Sub

    Private Sub RefreshWarnings()
        Dim warnings = CreditGenerator.ReviewWarnings(Ledger.Tracks)
        If warnings.Count = 0 Then
            _warningBox.Text = "要確認の曲はありません。" & vbCrLf & CreditGenerator.Disclaimer
        Else
            _warningBox.Text = String.Join(vbCrLf, warnings) & vbCrLf & vbCrLf &
                               CreditGenerator.Disclaimer
        End If
        _warningBox.SelectionStart = 0
        _warningBox.ScrollToCaret()
    End Sub

    Protected Sub GenerateCredit()
        _creditBox.Text = CreditGenerator.Generate(Ledger.Tracks, _includeOptional.Checked)
        _creditBox.SelectionStart = 0
        _creditBox.ScrollToCaret()
    End Sub

    Protected Function CreditText() As String
        Return _creditBox.Text
    End Function

    Private Sub OnGridSelection(sender As Object, e As EventArgs)
        If _grid.SelectedRows.Count = 0 Then Return
        Dim id = TryCast(_grid.SelectedRows(0).Tag, String)
        If String.IsNullOrEmpty(id) Then Return
        Dim t = Ledger.FindById(id)
        If t Is Nothing Then Return
        _selectedId = t.Id
        _titleBox.Text = t.Title
        _authorBox.Text = t.Author
        _sourceBox.Text = t.SourceName
        _urlBox.Text = t.SourceUrl
        _termsBox.Text = t.TermsMemo
        _creditTextBox.Text = t.CreditText
        _checkedBox.Text = t.CheckedDate
        _notesBox.Text = t.Notes
        _commercialBox.SelectedItem = TrackLabels.CommercialLabel(t.Commercial)
        _creditReqBox.SelectedItem = TrackLabels.CreditLabel(t.Credit)
        _categoryBox.SelectedItem = TrackLabels.CategoryLabel(t.Category)
    End Sub

    Private Function ReadFields(id As String) As TrackEntry
        Return New TrackEntry With {
            .Id = If(String.IsNullOrEmpty(id), Guid.NewGuid().ToString("N"), id),
            .Title = _titleBox.Text.Trim(),
            .Author = _authorBox.Text.Trim(),
            .SourceName = _sourceBox.Text.Trim(),
            .SourceUrl = _urlBox.Text.Trim(),
            .TermsMemo = _termsBox.Text.Trim(),
            .CreditText = _creditTextBox.Text.Trim(),
            .CheckedDate = _checkedBox.Text.Trim(),
            .Notes = _notesBox.Text.Trim(),
            .Commercial = TrackLabels.ParseCommercial(CStr(_commercialBox.SelectedItem)),
            .Category = TrackLabels.ParseCategory(CStr(_categoryBox.SelectedItem)),
            .Credit = TrackLabels.ParseCredit(CStr(_creditReqBox.SelectedItem))}
    End Function

    Private Sub ClearFields()
        _selectedId = ""
        For Each box In {_titleBox, _authorBox, _sourceBox, _urlBox, _termsBox,
                         _creditTextBox, _checkedBox, _notesBox}
            box.Clear()
        Next
        _commercialBox.SelectedIndex = 0
        _creditReqBox.SelectedIndex = 0
        _categoryBox.SelectedIndex = 0
    End Sub

    Private Sub SaveLedger()
        If DemoMode Then Return
        Try
            LedgerStore.Save(LedgerStore.DefaultPath, Ledger.Tracks)
        Catch ex As Exception
            MessageBox.Show("台帳の保存に失敗しました: " & ex.Message, "エラー",
                            MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub OnAdd(sender As Object, e As EventArgs)
        Dim entry = ReadFields("")
        Dim err = Ledger.Add(entry)
        If err <> "" Then
            MessageBox.Show(err, "入力確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        _selectedId = entry.Id
        SaveLedger()
        RefreshGrid()
        GenerateCredit()
        ShowStatus($"「{entry.Title}」を追加しました。")
    End Sub

    Private Sub OnUpdate(sender As Object, e As EventArgs)
        If _selectedId = "" Then
            MessageBox.Show("先に一覧から曲を選択してください。", "入力確認",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        Dim err = Ledger.Update(ReadFields(_selectedId))
        If err <> "" Then
            MessageBox.Show(err, "入力確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        SaveLedger()
        RefreshGrid()
        GenerateCredit()
        ShowStatus("選択した曲を更新しました。")
    End Sub

    Private Sub OnDelete(sender As Object, e As EventArgs)
        If _selectedId = "" Then
            MessageBox.Show("先に一覧から曲を選択してください。", "入力確認",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        Dim t = Ledger.FindById(_selectedId)
        If t Is Nothing Then Return
        Dim answer = MessageBox.Show(
            $"「{t.Title}」を台帳から削除しますか?" & vbCrLf &
            "削除後も「元に戻す」で直前の1件を復元できます。",
            "削除の確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
        If answer <> DialogResult.Yes Then Return
        Ledger.RemoveById(_selectedId)
        _selectedId = ""
        ClearFields()
        SaveLedger()
        RefreshGrid()
        GenerateCredit()
        ShowStatus($"「{t.Title}」を削除しました。「元に戻す」で復元できます。")
    End Sub

    Private Sub OnUndo(sender As Object, e As EventArgs)
        If Ledger.UndoRemove() Then
            SaveLedger()
            RefreshGrid()
            GenerateCredit()
            ShowStatus("削除した曲を元に戻しました。")
        End If
    End Sub

    Private Sub OnLoadSample(sender As Object, e As EventArgs)
        Dim answer = MessageBox.Show(
            "サンプル(ダミー曲4件)を読み込みます。現在の台帳表示は置き換わります。" & vbCrLf &
            "続行しますか?",
            "サンプル読込の確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
        If answer <> DialogResult.Yes Then Return
        Ledger.ReplaceAll(SampleData.CreateTracks())
        _selectedId = ""
        ClearFields()
        SaveLedger()
        RefreshGrid()
        GenerateCredit()
        ShowStatus("サンプル(ダミー曲)を読み込みました。不要な曲は削除してください。")
    End Sub


    ' ---- プロジェクト・クレジット(プロジェクト単位の素材選択+カテゴリ横断の概要欄文生成) ----

    Private Function BuildProjectPanel() As Control
        Dim root As New TableLayoutPanel With {
            .Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 2}
        root.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))
        root.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))
        root.RowStyles.Add(New RowStyle(SizeType.Absolute, 76))
        root.RowStyles.Add(New RowStyle(SizeType.Percent, 100))

        Dim top As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .WrapContents = True}
        top.Controls.Add(New Label With {.Text = "プロジェクト名:", .AutoSize = True,
                                         .Margin = New Padding(6, 8, 2, 0)})
        _projectNameBox.Width = 280
        top.Controls.Add(_projectNameBox)
        Dim refreshButton = MakeButton("素材一覧を更新")
        AddHandler refreshButton.Click, Sub(s, e) RefreshProjectList()
        top.Controls.Add(refreshButton)
        Dim saveButton = MakeButton("プロジェクトを保存")
        AddHandler saveButton.Click, AddressOf OnSaveProject
        top.Controls.Add(saveButton)
        Dim loadButton = MakeButton("保存済みを読込")
        AddHandler loadButton.Click, AddressOf OnLoadProject
        top.Controls.Add(loadButton)
        top.Controls.Add(New Label With {
            .Text = "使う素材にチェックを入れて「概要欄文を生成」を押してください。エンディングロール文の書き出しは有料版の機能です。",
            .AutoSize = True, .Margin = New Padding(6, 6, 2, 0)})
        root.Controls.Add(top, 0, 0)
        root.SetColumnSpan(top, 2)

        _projectList.Dock = DockStyle.Fill
        _projectList.CheckOnClick = True
        root.Controls.Add(_projectList, 0, 1)

        Dim right As New TableLayoutPanel With {
            .Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 2}
        right.RowStyles.Add(New RowStyle(SizeType.Absolute, 36))
        right.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        Dim buttons As New FlowLayoutPanel With {.Dock = DockStyle.Fill}
        Dim genButton = MakeButton("概要欄文を生成")
        AddHandler genButton.Click, Sub(s, e) GenerateProjectCredit()
        buttons.Controls.Add(genButton)
        Dim copyButton = MakeButton("概要欄文をコピー")
        AddHandler copyButton.Click, AddressOf OnCopyProjectCredit
        buttons.Controls.Add(copyButton)
        _projectIncludeOptional.Text = "クレジット任意の素材も含める"
        _projectIncludeOptional.AutoSize = True
        _projectIncludeOptional.Checked = True
        _projectIncludeOptional.Margin = New Padding(8, 7, 0, 0)
        buttons.Controls.Add(_projectIncludeOptional)
        right.Controls.Add(buttons, 0, 0)
        _projectCreditBox.Multiline = True
        _projectCreditBox.ScrollBars = ScrollBars.Vertical
        _projectCreditBox.Dock = DockStyle.Fill
        right.Controls.Add(_projectCreditBox, 0, 1)
        root.Controls.Add(right, 1, 1)
        Return root
    End Function

    Private Sub InitProjectTab()
        If DemoMode Then
            _currentProject = SampleData.CreateProject()
            _projectNameBox.Text = _currentProject.Name
            RefreshProjectList(New HashSet(Of String)(_currentProject.TrackIds))
            GenerateProjectCredit()
            Return
        End If
        Try
            Dim saved = ProjectStore.Load(ProjectStore.DefaultPath)
            If saved IsNot Nothing Then
                _currentProject = saved
                _projectNameBox.Text = saved.Name
                RefreshProjectList(New HashSet(Of String)(If(saved.TrackIds, New List(Of String)())))
            Else
                RefreshProjectList()
            End If
        Catch ex As Exception
            ShowStatus("プロジェクトの読み込みに失敗しました: " & ex.Message)
            RefreshProjectList()
        End Try
    End Sub

    Private Sub RefreshProjectList(Optional checkIds As HashSet(Of String) = Nothing)
        If _projectList Is Nothing Then Return
        Dim keep As HashSet(Of String)
        If checkIds IsNot Nothing Then
            keep = checkIds
        Else
            keep = New HashSet(Of String)(CheckedProjectIds())
        End If
        _projectList.Items.Clear()
        _projectListIds.Clear()
        For Each track In Ledger.Tracks
            Dim idx = _projectList.Items.Add(
                $"[{TrackLabels.CategoryLabel(track.Category)}] {track.Title} / {track.Author}")
            _projectListIds.Add(track.Id)
            If keep.Contains(track.Id) Then _projectList.SetItemChecked(idx, True)
        Next
    End Sub

    Private Function CheckedProjectIds() As List(Of String)
        Dim ids As New List(Of String)()
        For i = 0 To _projectList.CheckedIndices.Count - 1
            Dim idx = _projectList.CheckedIndices(i)
            If idx >= 0 AndAlso idx < _projectListIds.Count Then ids.Add(_projectListIds(idx))
        Next
        Return ids
    End Function

    Private Function CurrentProjectFromUi() As CreditProject
        If _currentProject Is Nothing Then _currentProject = New CreditProject()
        _currentProject.Name = _projectNameBox.Text.Trim()
        _currentProject.TrackIds = CheckedProjectIds()
        Return _currentProject
    End Function

    Private Sub GenerateProjectCredit()
        Dim project = CurrentProjectFromUi()
        _projectCreditBox.Text = CreditGenerator.GenerateProjectCredit(
            project, project.SelectTracks(Ledger.Tracks), _projectIncludeOptional.Checked)
        _projectCreditBox.SelectionStart = 0
        _projectCreditBox.ScrollToCaret()
    End Sub

    Private Sub OnSaveProject(sender As Object, e As EventArgs)
        Dim project = CurrentProjectFromUi()
        Dim err = CreditProject.Validate(project)
        If err <> "" Then
            MessageBox.Show(err, "入力確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        If DemoMode Then
            ShowStatus("サンプル表示中はプロジェクトを保存しません。")
            Return
        End If
        Try
            ProjectStore.Save(ProjectStore.DefaultPath, project)
            ShowStatus($"プロジェクト「{project.Name}」(素材{project.TrackIds.Count}件)を保存しました。")
        Catch ex As Exception
            MessageBox.Show("プロジェクトの保存に失敗しました: " & ex.Message, "エラー",
                            MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub OnLoadProject(sender As Object, e As EventArgs)
        Try
            Dim saved = ProjectStore.Load(ProjectStore.DefaultPath)
            If saved Is Nothing Then
                MessageBox.Show("保存済みのプロジェクトがありません。", "プロジェクト読込",
                                MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            _currentProject = saved
            _projectNameBox.Text = saved.Name
            RefreshProjectList(New HashSet(Of String)(If(saved.TrackIds, New List(Of String)())))
            GenerateProjectCredit()
            ShowStatus($"プロジェクト「{saved.Name}」を読み込みました。")
        Catch ex As Exception
            MessageBox.Show("プロジェクトの読み込みに失敗しました: " & ex.Message, "エラー",
                            MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub OnCopyProjectCredit(sender As Object, e As EventArgs)
        If String.IsNullOrWhiteSpace(_projectCreditBox.Text) Then GenerateProjectCredit()
        Clipboard.SetText(_projectCreditBox.Text)
        ShowStatus("概要欄文をコピーしました。YouTubeの概要欄などに貼り付けてください。")
    End Sub

    Private Sub OnCopyCredit(sender As Object, e As EventArgs)
        If String.IsNullOrWhiteSpace(_creditBox.Text) Then GenerateCredit()
        Clipboard.SetText(_creditBox.Text)
        ShowStatus("クレジット文をコピーしました。配信の概要欄などに貼り付けてください。")
    End Sub
End Class
