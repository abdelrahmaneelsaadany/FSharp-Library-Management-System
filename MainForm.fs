namespace LibraryManagementSystem

open System
open System.Drawing
open System.Windows.Forms
open LibraryManagementSystem.LibraryManager

type MainForm() as this =
    inherit Form()

    // العناصر
    let lblTitle = new Label(Text = "F# Library Management System", Dock = DockStyle.Top, Height = 60,
                            TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 20.0f, FontStyle.Bold),
                            ForeColor = Color.DarkBlue)

    let searchPanel = new FlowLayoutPanel(Dock = DockStyle.Top, Height = 70, Padding = Padding(15), AutoSize = true)
    let txtSearch = new TextBox(Width = 350, Font = new Font("Segoe UI", 11.0f))
    let btnSearch = new Button(Text = "Search", Width = 110, Height = 35)

    let inputPanel = new FlowLayoutPanel(Dock = DockStyle.Top, Height = 110, Padding = Padding(15), AutoSize = true)
    let txtTitle = new TextBox(Width = 220, PlaceholderText = "Book Title")
    let txtAuthor = new TextBox(Width = 220, PlaceholderText = "Author Name")
    let btnAdd = new Button(Text = "Add Book", Width = 130, Height = 40, BackColor = Color.ForestGreen, ForeColor = Color.White, Font = new Font("Segoe UI", 10.0f, FontStyle.Bold))

    let actionPanel = new FlowLayoutPanel(Dock = DockStyle.Top, Height = 80, Padding = Padding(15), AutoSize = true)
    let txtId = new TextBox(Width = 100, PlaceholderText = "ID")
    let btnBorrow = new Button(Text = "Borrow", Width = 100, Height = 35, BackColor = Color.Orange)
    let btnReturn = new Button(Text = "Return", Width = 100, Height = 35, BackColor = Color.RoyalBlue, ForeColor = Color.White)
    let btnEdit = new Button(Text = "Edit", Width = 90, Height = 35, BackColor = Color.Goldenrod)
    let btnDelete = new Button(Text = "Delete", Width = 90, Height = 35, BackColor = Color.Crimson, ForeColor = Color.White)
    let btnSaveEdit = new Button(Text = "Save Edit", Width = 110, Height = 35, BackColor = Color.MediumSeaGreen, ForeColor = Color.White, Visible = false)

    let lstBooks = new ListView(Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true,
                                Font = new Font("Segoe UI", 10.5f))

    let mutable editingId = -1

    let refreshList () =
        lstBooks.Items.Clear()
        for book in GetAllBooks() do
            let item = ListViewItem([| string book.Id; book.Title; book.Author; if book.IsAvailable then "Available" else "Borrowed" |])
            item.BackColor <- if book.IsAvailable then Color.White else Color.LightCoral
            lstBooks.Items.Add(item) |> ignore

    do
        // الأعمدة
        lstBooks.Columns.Add("ID", 70) |> ignore
        lstBooks.Columns.Add("Title", 300) |> ignore
        lstBooks.Columns.Add("Author", 220) |> ignore
        lstBooks.Columns.Add("Status", 120) |> ignore

        // ترتيب العناصر في الـ Panels
        searchPanel.Controls.AddRange([| new Label(Text = "Search:", Width = 70); txtSearch; btnSearch |])
        inputPanel.Controls.AddRange([| new Label(Text = "Title:", Width = 60); txtTitle; new Label(Text = "   Author:", Width = 70); txtAuthor; btnAdd |])
        actionPanel.Controls.AddRange([| 
            new Label(Text = "Book ID:", Width = 80)
            txtId
            btnBorrow
            btnReturn
            btnEdit
            btnDelete
            btnSaveEdit
        |])

        // إضافة كل الـ Panels للـ Form
        this.Controls.AddRange([| lstBooks; actionPanel; inputPanel; searchPanel; lblTitle |])

        // إعدادات الـ Form
        this.Text <- "F# Library Management System - Full CRUD"
        this.Size <- Size(940, 680)
        this.StartPosition <- FormStartPosition.CenterScreen
        this.PerformLayout()  // مهم جدًا

        // تحميل البيانات
        LoadData()
        this.Load.Add(fun _ -> refreshList())

        // الأحداث
        btnSearch.Click.Add(fun _ ->
            let results = SearchBooks txtSearch.Text
            lstBooks.Items.Clear()
            for book in results do
                let item = ListViewItem([| string book.Id; book.Title; book.Author; if book.IsAvailable then "Available" else "Borrowed" |])
                item.BackColor <- if book.IsAvailable then Color.White else Color.LightCoral
                lstBooks.Items.Add(item) |> ignore
        )

        btnAdd.Click.Add(fun _ ->
            if String.IsNullOrWhiteSpace(txtTitle.Text) || String.IsNullOrWhiteSpace(txtAuthor.Text) then
                MessageBox.Show("Please enter title and author.") |> ignore
            else
                AddBook txtTitle.Text txtAuthor.Text
                txtTitle.Clear(); txtAuthor.Clear()
                refreshList()
        )

        btnBorrow.Click.Add(fun _ ->
            match Int32.TryParse(txtId.Text) with
            | (true, id) -> 
                if BorrowBook id then
                    MessageBox.Show("Borrowed successfully!") |> ignore
                    txtId.Clear(); refreshList()
                else MessageBox.Show("Not available.") |> ignore
            | _ -> MessageBox.Show("Invalid ID.") |> ignore
        )

        btnReturn.Click.Add(fun _ ->
            match Int32.TryParse(txtId.Text) with
            | (true, id) -> 
                if ReturnBook id then
                    MessageBox.Show("Returned successfully!") |> ignore
                    txtId.Clear(); refreshList()
                else MessageBox.Show("Wasn't borrowed.") |> ignore
            | _ -> MessageBox.Show("Invalid ID.") |> ignore
        )

        btnEdit.Click.Add(fun _ ->
            if lstBooks.SelectedItems.Count > 0 then
                let item = lstBooks.SelectedItems.[0]
                editingId <- int item.SubItems.[0].Text
                txtTitle.Text <- item.SubItems.[1].Text
                txtAuthor.Text <- item.SubItems.[2].Text
                btnSaveEdit.Visible <- true
                btnAdd.Enabled <- false
                actionPanel.PerformLayout()  // عشان Save Edit يظهر فورًا
        )

        btnSaveEdit.Click.Add(fun _ ->
            if editingId > 0 && UpdateBook editingId txtTitle.Text txtAuthor.Text then
                MessageBox.Show("Book updated successfully!") |> ignore
                editingId <- -1
                txtTitle.Clear(); txtAuthor.Clear()
                btnSaveEdit.Visible <- false
                btnAdd.Enabled <- true
                actionPanel.PerformLayout()
                refreshList()
        )

        btnDelete.Click.Add(fun _ ->
            if lstBooks.SelectedItems.Count > 0 then
                let item = lstBooks.SelectedItems.[0]
                let title = item.SubItems.[1].Text
                if MessageBox.Show($"Delete \"{title}\" permanently?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) = DialogResult.Yes then
                    if DeleteBook (int item.SubItems.[0].Text) then
                        MessageBox.Show("Book deleted!") |> ignore
                        refreshList()
        )

        this.FormClosing.Add(fun _ -> SaveData())