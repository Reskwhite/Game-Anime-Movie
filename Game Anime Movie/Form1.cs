using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;

namespace Game_Anime_Movie
{
    public class ListItem
    {
        public string Title { get; set; }
        public DateTime AddedDate { get; set; }
        public bool IsPinned { get; set; }

        public ListItem(string title)
        {
            Title = title;
            AddedDate = DateTime.Now;
            IsPinned = false;
        }
    }

    public partial class Form1 : Form
    {
        // Данные
        private readonly Dictionary<string, List<ListItem>> items = new();
        private readonly Dictionary<string, List<ListItem>> archives = new();
        private readonly string dataFile = "data.json";
        private readonly string backupFolder = "backups";
        private const string flagFile = "normal_shutdown.flag";
        private bool isDarkMode = true;
        private bool highlightEnabled = false;

        // Цвета тёмной темы
        private Color darkBack = Color.FromArgb(45, 45, 48);
        private Color darkSecond = Color.FromArgb(60, 60, 65);
        private Color darkPanel = Color.FromArgb(50, 50, 55);
        private Color darkText = Color.White;
        private Color darkBorder = Color.FromArgb(100, 120, 140);
        private Color darkPin = Color.Gold;

        // Цвета светлой темы
        private Color lightBack = Color.FromArgb(240, 240, 245);
        private Color lightSecond = Color.FromArgb(220, 220, 225);
        private Color lightPanel = Color.FromArgb(230, 230, 235);
        private Color lightText = Color.Black;
        private Color lightBorder = Color.FromArgb(80, 100, 120);
        private Color lightPin = Color.Orange;

        // Текущие цвета (зависят от темы)
        private Color backColor => isDarkMode ? darkBack : lightBack;
        private Color secondColor => isDarkMode ? darkSecond : lightSecond;
        private Color panelColor => isDarkMode ? darkPanel : lightPanel;
        private Color textColor => isDarkMode ? darkText : lightText;
        private Color borderColor => isDarkMode ? darkBorder : lightBorder;
        private Color pinColor => isDarkMode ? darkPin : lightPin;

        // Цвета подсветки (не зависят от темы)
        private Color highlightGreen = Color.FromArgb(80, 180, 80);
        private Color highlightOrange = Color.FromArgb(220, 140, 40);
        private Color highlightRed = Color.FromArgb(200, 60, 60);

        public Form1()
        {
            InitializeComponent();
            SetupUI();
            LoadData();
            ApplyTheme();
        }

        // Применение темы ко всем элементам
        private void ApplyTheme()
        {
            this.BackColor = backColor;
            foreach (Control c in Controls)
            {
                if (c is TabControl tc)
                {
                    tc.BackColor = backColor;
                    foreach (TabPage tp in tc.TabPages)
                    {
                        tp.BackColor = backColor;
                        ApplyThemeToTab(tp);
                    }
                }
            }
        }

        private void ApplyThemeToTab(TabPage tab)
        {
            foreach (Control c in tab.Controls)
            {
                if (c is TableLayoutPanel tlp)
                {
                    tlp.BackColor = backColor;
                    foreach (Control child in tlp.Controls)
                    {
                        if (child is Panel p)
                        {
                            p.BackColor = backColor;
                            foreach (Control btn in p.Controls)
                            {
                                if (btn is Button b)
                                {
                                    b.BackColor = secondColor;
                                    b.ForeColor = textColor;
                                    b.FlatAppearance.BorderColor = borderColor;
                                }
                                else if (btn is TextBox tb)
                                {
                                    tb.BackColor = secondColor;
                                    tb.ForeColor = textColor;
                                }
                            }
                        }
                        else if (child is FlowLayoutPanel flp)
                        {
                            flp.BackColor = panelColor;
                            foreach (Panel itemPanel in flp.Controls)
                            {
                                ApplyThemeToItemPanel(itemPanel);
                            }
                        }
                    }
                }
            }
        }

        private void ApplyThemeToItemPanel(Panel itemPanel)
        {
            foreach (Control c in itemPanel.Controls)
            {
                if (c is Label l)
                {
                    l.ForeColor = textColor;
                }
                else if (c is Button b && (b.Text == "★" || b.Text == "☆"))
                {
                    b.ForeColor = b.Text == "★" ? pinColor : Color.Gray;
                }
            }
            itemPanel.Invalidate();
        }

        // Определение цвета подсветки по дате
        private Color GetHighlightColor(DateTime addedDate)
        {
            if (!highlightEnabled) return borderColor;

            var daysOld = (DateTime.Now - addedDate).Days;

            if (daysOld < 90) return highlightGreen;
            if (daysOld < 180) return highlightOrange;
            return highlightRed;
        }

        // Создание интерфейса
        private void SetupUI()
        {
            this.Text = "Game Anime Movie";
            this.Size = new Size(1200, 700);
            this.MinimumSize = new Size(800, 500);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormClosing += Form1_FormClosing;

            if (!Directory.Exists(backupFolder))
                Directory.CreateDirectory(backupFolder);

            var tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10)
            };

            var tabGames = new TabPage("Игры");
            var tabAnime = new TabPage("Аниме");
            var tabMovies = new TabPage("Фильмы");

            tabControl.TabPages.Add(tabGames);
            tabControl.TabPages.Add(tabAnime);
            tabControl.TabPages.Add(tabMovies);

            items["Игры"] = new List<ListItem>();
            items["Аниме"] = new List<ListItem>();
            items["Фильмы"] = new List<ListItem>();

            archives["Игры"] = new List<ListItem>();
            archives["Аниме"] = new List<ListItem>();
            archives["Фильмы"] = new List<ListItem>();

            SetupTabContent(tabGames, "Игры");
            SetupTabContent(tabAnime, "Аниме");
            SetupTabContent(tabMovies, "Фильмы");

            this.Controls.Add(tabControl);
        }

        // Настройка содержимого вкладки
        private void SetupTabContent(TabPage tab, string category)
        {
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0)
            };
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            // Верхняя панель с кнопками
            var topPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 8,
                RowCount = 1,
                Padding = new Padding(10, 8, 10, 8),
                Height = 50,
                Margin = new Padding(0)
            };

            topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20)); // поле ввода
            topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));  // Очистить
            topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100)); // Сортировка
            topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));  // Архив
            topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100)); // Статистика
            topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));  // Слот
            topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100)); // Подсветка
            topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));  // Тема

            var inputBox = new TextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 10),
                Padding = new Padding(5),
                BackColor = secondColor,
                ForeColor = textColor
            };
            inputBox.Paint += (s, e) =>
            {
                using var pen = new Pen(borderColor, 1);
                e.Graphics.DrawRectangle(pen, 0, 0, inputBox.Width - 1, inputBox.Height - 1);
            };

            var clearButton = new Button { Text = "Очистить", Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9) };
            var sortButton = new Button { Text = "Сортировка", Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9) };
            var archiveButton = new Button { Text = "Архив", Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9) };
            var statsButton = new Button { Text = "Статистика", Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9) };
            var rouletteButton = new Button { Text = "🎰 Слот", Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9) };
            var highlightButton = new Button { Text = "Подсветка", Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9) };
            var themeButton = new Button { Text = "🌓 Тема", Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9) };

            topPanel.Controls.Add(inputBox, 0, 0);
            topPanel.Controls.Add(clearButton, 1, 0);
            topPanel.Controls.Add(sortButton, 2, 0);
            topPanel.Controls.Add(archiveButton, 3, 0);
            topPanel.Controls.Add(statsButton, 4, 0);
            topPanel.Controls.Add(rouletteButton, 5, 0);
            topPanel.Controls.Add(highlightButton, 6, 0);
            topPanel.Controls.Add(themeButton, 7, 0);

            // Панель для списка
            var listPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                WrapContents = false,
                FlowDirection = FlowDirection.TopDown,
                Padding = new Padding(10)
            };

            // Обновление ширины элементов при изменении размера
            listPanel.Resize += (s, e) =>
            {
                foreach (Control c in listPanel.Controls)
                {
                    if (c is Panel p)
                    {
                        p.Width = listPanel.ClientSize.Width - 30;
                    }
                }
            };

            listPanel.Layout += (s, e) =>
            {
                foreach (Control c in listPanel.Controls)
                {
                    if (c is Panel p)
                    {
                        p.Width = listPanel.ClientSize.Width - 30;
                    }
                }
            };

            // Логика кнопок
            clearButton.Click += (s, e) =>
            {
                if (listPanel.Controls.Count == 0) return;
                if (MessageBox.Show("Вы точно хотите очистить весь список?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    items[category].Clear();
                    listPanel.Controls.Clear();
                    SaveData();
                }
            };

            sortButton.Click += (s, e) =>
            {
                items[category] = items[category].OrderBy(x => x.Title).ToList();
                RefreshList(listPanel, category, false);
                SaveData();
            };

            archiveButton.Click += (s, e) =>
            {
                using var archiveForm = new ArchiveForm(category, archives[category], isDarkMode);
                archiveForm.ShowDialog();
                SaveData();
            };

            statsButton.Click += (s, e) =>
            {
                using var statsForm = new StatisticsForm(category, items[category], archives[category], isDarkMode);
                statsForm.ShowDialog();
            };

            rouletteButton.Click += (s, e) =>
            {
                using var roulette = new RouletteForm(items[category], isDarkMode);
                roulette.ShowDialog();
            };

            highlightButton.Click += (s, e) =>
            {
                highlightEnabled = !highlightEnabled;
                highlightButton.BackColor = highlightEnabled ? Color.FromArgb(80, 140, 200) : secondColor;
                RefreshAllLists();
                SaveData();
            };

            themeButton.Click += (s, e) =>
            {
                isDarkMode = !isDarkMode;
                ApplyTheme();
                RefreshAllLists();
            };

            inputBox.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter && !string.IsNullOrWhiteSpace(inputBox.Text))
                {
                    var newItem = new ListItem(inputBox.Text);
                    items[category].Add(newItem);
                    AddItemToList(listPanel, newItem, category, false);
                    inputBox.Clear();
                    SaveData();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };

            panel.Controls.Add(topPanel, 0, 0);
            panel.Controls.Add(listPanel, 0, 1);
            tab.Controls.Add(panel);
        }

        // Добавление элемента в список
        private void AddItemToList(FlowLayoutPanel listPanel, ListItem item, string category, bool isArchive)
            => listPanel.Controls.Add(CreateItemPanel(listPanel, item, category, isArchive));

        // Создание панели элемента
        private Panel CreateItemPanel(FlowLayoutPanel listPanel, ListItem item, string category, bool isArchive)
        {
            var itemPanel = new Panel
            {
                Width = listPanel.ClientSize.Width - 30,
                Height = 55,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, 5),
                Padding = new Padding(5),
                Tag = item
            };

            itemPanel.Paint += (s, e) =>
            {
                var rect = new Rectangle(0, 0, itemPanel.Width - 1, itemPanel.Height - 1);
                Color border;
                if (isArchive)
                {
                    border = isDarkMode ? Color.FromArgb(120, 100, 80) : Color.FromArgb(160, 140, 120);
                }
                else
                {
                    border = GetHighlightColor(item.AddedDate);
                }
                using var pen = new Pen(border, 1);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.DrawRectangle(pen, rect);
            };

            var titleLabel = new Label
            {
                Text = item.Title,
                Location = new Point(32, 5),
                Width = itemPanel.Width - 50,
                Height = 22,
                ForeColor = textColor,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                AutoEllipsis = true
            };

            var dateLabel = new Label
            {
                Text = item.AddedDate.ToString("dd.MM.yyyy HH:mm"),
                Location = new Point(32, 28),
                Width = itemPanel.Width - 50,
                Height = 18,
                ForeColor = textColor,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8),
                AutoEllipsis = true
            };

            var pinButton = new Button
            {
                Text = item.IsPinned ? "★" : "☆",
                Location = new Point(5, 12),
                Size = new Size(22, 22),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                ForeColor = item.IsPinned ? pinColor : Color.Gray,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                TabStop = false,
                Tag = item
            };
            pinButton.FlatAppearance.BorderSize = 0;
            pinButton.FlatAppearance.MouseOverBackColor = secondColor;
            pinButton.Click += (s, e) =>
            {
                item.IsPinned = !item.IsPinned;
                RefreshList(listPanel, category, isArchive);
                SaveData();
            };

            var menu = new ContextMenuStrip();
            var copyItem = new ToolStripMenuItem("Копировать название");
            copyItem.Click += (s, e) => Clipboard.SetText(item.Title);
            menu.Items.Add(copyItem);

            if (isArchive)
            {
                var deleteItem = new ToolStripMenuItem("Удалить из архива") { ForeColor = Color.Red };
                deleteItem.Click += (s, e) =>
                {
                    if (MessageBox.Show($"Удалить \"{item.Title}\" из архива?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        archives[category].Remove(item);
                        listPanel.Controls.Remove(itemPanel);
                        SaveData();
                    }
                };
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add(deleteItem);
            }
            else
            {
                var archiveItem = new ToolStripMenuItem("В архив");
                archiveItem.Click += (s, e) =>
                {
                    archives[category].Add(item);
                    items[category].Remove(item);
                    listPanel.Controls.Remove(itemPanel);
                    SaveData();
                };
                var deleteItem = new ToolStripMenuItem("Удалить") { ForeColor = Color.Red };
                deleteItem.Click += (s, e) =>
                {
                    if (MessageBox.Show($"Удалить \"{item.Title}\"?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        items[category].Remove(item);
                        listPanel.Controls.Remove(itemPanel);
                        SaveData();
                    }
                };
                menu.Items.Add(archiveItem);
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add(deleteItem);
            }

            titleLabel.ContextMenuStrip = menu;
            dateLabel.ContextMenuStrip = menu;
            pinButton.ContextMenuStrip = menu;

            itemPanel.Controls.Add(pinButton);
            itemPanel.Controls.Add(titleLabel);
            itemPanel.Controls.Add(dateLabel);

            void UpdateWidth()
            {
                if (itemPanel.IsDisposed) return;
                itemPanel.Width = listPanel.ClientSize.Width - 30;
                titleLabel.Width = itemPanel.Width - 50;
                dateLabel.Width = itemPanel.Width - 50;
                itemPanel.Invalidate();
            }

            listPanel.SizeChanged += (s, e) => UpdateWidth();
            UpdateWidth();

            return itemPanel;
        }

        // Обновление списка
        private void RefreshList(FlowLayoutPanel listPanel, string category, bool isArchive)
        {
            listPanel.SuspendLayout();
            listPanel.Controls.Clear();

            var source = isArchive ? archives[category] : items[category];
            var pinned = source.Where(x => x.IsPinned).OrderBy(x => x.Title).ToList();
            var unpinned = source.Where(x => !x.IsPinned).OrderBy(x => x.Title).ToList();

            foreach (var item in pinned) AddItemToList(listPanel, item, category, isArchive);
            foreach (var item in unpinned) AddItemToList(listPanel, item, category, isArchive);

            // Отступ для последнего элемента
            var spacer = new Panel
            {
                Height = 5,
                Width = listPanel.ClientSize.Width - 30,
                BackColor = Color.Transparent
            };
            listPanel.Controls.Add(spacer);

            listPanel.ResumeLayout();
        }

        // Обновление всех списков
        private void RefreshAllLists()
        {
            foreach (TabPage tab in ((TabControl)Controls[0]).TabPages)
            {
                string category = tab.Text;
                var listPanel = (FlowLayoutPanel)((TableLayoutPanel)tab.Controls[0]).Controls[1];
                RefreshList(listPanel, category, false);
            }
        }

        // Сохранение данных
        private void SaveData()
        {
            try
            {
                var saveData = new SaveData
                {
                    Items = items,
                    Archives = archives,
                    HighlightEnabled = highlightEnabled
                };
                var json = JsonSerializer.Serialize(saveData, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(dataFile, json);
            }
            catch { }
        }

        // Загрузка данных
        private void LoadData()
        {
            if (!File.Exists(dataFile))
            {
                CheckForCrashRecovery();
                return;
            }
            try
            {
                var json = File.ReadAllText(dataFile);
                var saveData = JsonSerializer.Deserialize<SaveData>(json);
                if (saveData != null)
                {
                    foreach (var kv in saveData.Items) if (items.ContainsKey(kv.Key)) items[kv.Key] = kv.Value;
                    foreach (var kv in saveData.Archives) if (archives.ContainsKey(kv.Key)) archives[kv.Key] = kv.Value;
                    highlightEnabled = saveData.HighlightEnabled;

                    RefreshAllLists();
                }
                CheckForCrashRecovery();
            }
            catch { CheckForCrashRecovery(); }
        }

        // Проверка на аварийное завершение
        private void CheckForCrashRecovery()
        {
            if (!File.Exists(flagFile) && Directory.Exists(backupFolder))
            {
                var backups = Directory.GetFiles(backupFolder, "backup_*.json")
                                       .OrderByDescending(f => f)
                                       .Take(10)
                                       .ToList();

                if (backups.Any())
                {
                    var result = MessageBox.Show(
                        "Обнаружено некорректное завершение программы.\nВосстановить данные из последней резервной копии?",
                        "Восстановление",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);

                    if (result == DialogResult.Yes)
                    {
                        try
                        {
                            var saveData = JsonSerializer.Deserialize<SaveData>(File.ReadAllText(backups.First()));
                            if (saveData != null)
                            {
                                items.Clear();
                                archives.Clear();
                                foreach (var kv in saveData.Items) items[kv.Key] = kv.Value;
                                foreach (var kv in saveData.Archives) archives[kv.Key] = kv.Value;
                                highlightEnabled = saveData.HighlightEnabled;
                                MessageBox.Show("Данные восстановлены.", "Успешно", MessageBoxButtons.OK, MessageBoxIcon.Information);
                                RefreshAllLists();
                            }
                        }
                        catch { }
                    }
                }
            }
            try { File.Delete(flagFile); } catch { }
        }

        // Закрытие формы
        private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            try
            {
                var saveData = new SaveData
                {
                    Items = items,
                    Archives = archives,
                    HighlightEnabled = highlightEnabled
                };
                var json = JsonSerializer.Serialize(saveData, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(dataFile, json);

                var backupName = $"backup_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.json";
                File.WriteAllText(Path.Combine(backupFolder, backupName), json);

                var backups = Directory.GetFiles(backupFolder, "backup_*.json")
                                       .OrderByDescending(f => f)
                                       .ToList();
                if (backups.Count > 10)
                {
                    foreach (var old in backups.Skip(10))
                    {
                        try { File.Delete(old); } catch { }
                    }
                }

                File.WriteAllText(flagFile, "normal");
            }
            catch { }
        }
    }

    // Класс для сохранения данных
    public class SaveData
    {
        public Dictionary<string, List<ListItem>> Items { get; set; } = new();
        public Dictionary<string, List<ListItem>> Archives { get; set; } = new();
        public bool HighlightEnabled { get; set; } = false;
    }

    // Форма архива
    public class ArchiveForm : Form
    {
        public ArchiveForm(string category, List<ListItem> archivedItems, bool isDarkMode)
        {
            this.Text = $"Архив - {category}";
            this.Size = new Size(600, 500);
            this.StartPosition = FormStartPosition.CenterParent;
            this.KeyPreview = true;
            this.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) this.Close(); };
            this.BackColor = isDarkMode ? Color.FromArgb(45, 45, 48) : Color.FromArgb(240, 240, 245);
            this.ForeColor = isDarkMode ? Color.White : Color.Black;

            var mainPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(10) };
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var topPanel = new Panel { Dock = DockStyle.Fill };
            topPanel.Controls.Add(new Label
            {
                Text = $"Архив: {category}",
                Location = new Point(10, 5),
                Size = new Size(300, 30),
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = isDarkMode ? Color.White : Color.Black
            });

            var listPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                WrapContents = false,
                FlowDirection = FlowDirection.TopDown,
                Padding = new Padding(10),
                BackColor = isDarkMode ? Color.FromArgb(50, 50, 55) : Color.FromArgb(230, 230, 235)
            };

            foreach (var item in archivedItems)
            {
                listPanel.Controls.Add(CreateArchiveItemPanel(listPanel, item, archivedItems, isDarkMode));
            }

            mainPanel.Controls.Add(topPanel, 0, 0);
            mainPanel.Controls.Add(listPanel, 0, 1);
            this.Controls.Add(mainPanel);
        }

        private Panel CreateArchiveItemPanel(FlowLayoutPanel listPanel, ListItem item, List<ListItem> archivedItems, bool isDarkMode)
        {
            var itemPanel = new Panel
            {
                Width = listPanel.ClientSize.Width - 30,
                Height = 55,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, 5),
                Padding = new Padding(5)
            };

            itemPanel.Paint += (s, e) =>
            {
                var rect = new Rectangle(0, 0, itemPanel.Width - 1, itemPanel.Height - 1);
                using var pen = new Pen(isDarkMode ? Color.FromArgb(120, 100, 80) : Color.FromArgb(160, 140, 120), 1);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.DrawRectangle(pen, rect);
            };

            var titleLabel = new Label
            {
                Text = item.Title,
                Location = new Point(10, 5),
                Width = itemPanel.Width - 20,
                Height = 22,
                ForeColor = isDarkMode ? Color.White : Color.Black,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                AutoEllipsis = true
            };

            var dateLabel = new Label
            {
                Text = item.AddedDate.ToString("dd.MM.yyyy HH:mm"),
                Location = new Point(10, 28),
                Width = itemPanel.Width - 20,
                Height = 18,
                ForeColor = isDarkMode ? Color.FromArgb(200, 200, 200) : Color.FromArgb(80, 80, 80),
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8),
                AutoEllipsis = true
            };

            var menu = new ContextMenuStrip();
            var copyItem = new ToolStripMenuItem("Копировать");
            copyItem.Click += (s, e) => Clipboard.SetText(item.Title);
            var deleteItem = new ToolStripMenuItem("Удалить") { ForeColor = Color.Red };
            deleteItem.Click += (s, e) =>
            {
                if (MessageBox.Show($"Удалить \"{item.Title}\" из архива?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    archivedItems.Remove(item);
                    listPanel.Controls.Remove(itemPanel);
                }
            };
            menu.Items.Add(copyItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(deleteItem);

            titleLabel.ContextMenuStrip = menu;
            dateLabel.ContextMenuStrip = menu;
            itemPanel.Controls.Add(titleLabel);
            itemPanel.Controls.Add(dateLabel);

            void UpdateWidth()
            {
                if (itemPanel.IsDisposed) return;
                itemPanel.Width = listPanel.ClientSize.Width - 30;
                titleLabel.Width = itemPanel.Width - 20;
                dateLabel.Width = itemPanel.Width - 20;
                itemPanel.Invalidate();
            }
            listPanel.SizeChanged += (s, e) => UpdateWidth();
            UpdateWidth();
            return itemPanel;
        }
    }

    // Форма статистики
    public class StatisticsForm : Form
    {
        public StatisticsForm(string category, List<ListItem> items, List<ListItem> archives, bool isDarkMode)
        {
            this.Text = $"Статистика - {category}";
            this.Size = new Size(700, 550);
            this.StartPosition = FormStartPosition.CenterParent;
            this.KeyPreview = true;
            this.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) this.Close(); };
            this.BackColor = isDarkMode ? Color.FromArgb(45, 45, 48) : Color.FromArgb(240, 240, 245);
            this.ForeColor = isDarkMode ? Color.White : Color.Black;

            var mainPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(25) };
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));

            var titleLabel = new Label
            {
                Text = $"📊 Статистика: {category}",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = isDarkMode ? Color.White : Color.Black
            };

            var statsContainer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = isDarkMode ? Color.FromArgb(50, 50, 55) : Color.FromArgb(230, 230, 235),
                Padding = new Padding(20)
            };

            int total = items.Count;
            int archived = archives.Count;
            int today = items.Count(x => x.AddedDate.Date == DateTime.Today);
            int thisWeek = items.Count(x => x.AddedDate >= DateTime.Today.AddDays(-7));
            int thisMonth = items.Count(x => x.AddedDate.Month == DateTime.Today.Month && x.AddedDate.Year == DateTime.Today.Year);
            var mostActive = items.GroupBy(x => x.AddedDate.Date).OrderByDescending(g => g.Count()).FirstOrDefault();
            string mostText = mostActive != null ? $"{mostActive.Key:dd.MM.yyyy} (добавлено: {mostActive.Count()})" : "—";

            int y = 10, labelWidth = 250, valueX = labelWidth + 30;
            AddStatLine(statsContainer, ref y, "📋 Всего в списке:", total.ToString(), labelWidth, valueX, isDarkMode);
            AddStatLine(statsContainer, ref y, "📦 В архиве:", archived.ToString(), labelWidth, valueX, isDarkMode);
            AddStatLine(statsContainer, ref y, "➕ Добавлено сегодня:", today.ToString(), labelWidth, valueX, isDarkMode);
            AddStatLine(statsContainer, ref y, "📅 Добавлено за неделю:", thisWeek.ToString(), labelWidth, valueX, isDarkMode);
            AddStatLine(statsContainer, ref y, "📆 Добавлено за месяц:", thisMonth.ToString(), labelWidth, valueX, isDarkMode);
            AddStatLine(statsContainer, ref y, "🔥 Самый активный день:", mostText, labelWidth, valueX, isDarkMode);

            var closeButton = new Button
            {
                Text = "Закрыть",
                Size = new Size(150, 45),
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.OK,
                Font = new Font("Segoe UI", 12),
                BackColor = isDarkMode ? Color.FromArgb(60, 60, 65) : Color.FromArgb(220, 220, 225),
                ForeColor = isDarkMode ? Color.White : Color.Black
            };
            var buttonPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            closeButton.Location = new Point((buttonPanel.Width - closeButton.Width) / 2, (buttonPanel.Height - closeButton.Height) / 2);
            buttonPanel.Resize += (s, e) => closeButton.Location = new Point((buttonPanel.Width - closeButton.Width) / 2, (buttonPanel.Height - closeButton.Height) / 2);
            buttonPanel.Controls.Add(closeButton);

            mainPanel.Controls.Add(titleLabel, 0, 0);
            mainPanel.Controls.Add(statsContainer, 0, 1);
            mainPanel.Controls.Add(buttonPanel, 0, 2);
            this.Controls.Add(mainPanel);
        }

        private void AddStatLine(Panel container, ref int y, string label, string value, int labelWidth, int valueX, bool isDarkMode)
        {
            var labelCtrl = new Label
            {
                Text = label,
                Location = new Point(10, y),
                Size = new Size(labelWidth, 30),
                ForeColor = isDarkMode ? Color.FromArgb(220, 220, 220) : Color.FromArgb(40, 40, 40),
                Font = new Font("Segoe UI", 12),
                TextAlign = ContentAlignment.MiddleLeft
            };
            var valueCtrl = new Label
            {
                Text = value,
                Location = new Point(valueX, y),
                Size = new Size(300, 30),
                ForeColor = isDarkMode ? Color.White : Color.Black,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };
            container.Controls.Add(labelCtrl);
            container.Controls.Add(valueCtrl);
            container.Controls.Add(new Panel
            {
                Location = new Point(10, y + 35),
                Size = new Size(container.Width - 40, 1),
                BackColor = isDarkMode ? Color.FromArgb(80, 80, 85) : Color.FromArgb(180, 180, 185)
            });
            y += 50;
        }
    }

    // Форма рулетки
    public class RouletteForm : Form
    {
        private List<ListItem> items;
        private Random rand = new Random();
        private SlotReel reel = null!;
        private Button spinButton = null!;
        private System.Windows.Forms.Timer autoStopTimer = null!;

        public RouletteForm(List<ListItem> source, bool isDarkMode)
        {
            items = source.Where(x => !x.IsPinned).ToList();
            if (items.Count == 0)
            {
                MessageBox.Show("Нет доступных элементов для выбора.");
                return;
            }

            this.Text = "🎰 Слот-рулетка";
            this.Size = new Size(400, 300);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = this.MinimizeBox = false;
            this.BackColor = isDarkMode ? Color.FromArgb(45, 45, 48) : Color.FromArgb(240, 240, 245);
            this.ForeColor = isDarkMode ? Color.White : Color.Black;

            reel = new SlotReel(items.Select(x => x.Title).ToList(), isDarkMode)
            {
                Location = new Point(50, 30),
                Size = new Size(300, 120)
            };

            spinButton = new Button
            {
                Text = "Крутить",
                Size = new Size(120, 40),
                Location = new Point(140, 180),
                BackColor = isDarkMode ? Color.FromArgb(60, 60, 65) : Color.FromArgb(220, 220, 225),
                ForeColor = isDarkMode ? Color.White : Color.Black,
                FlatStyle = FlatStyle.Flat
            };

            spinButton.Click += (s, e) =>
            {
                reel.StartSpin();
                spinButton.Enabled = false;
                spinButton.Text = "Крутится...";

                autoStopTimer = new System.Windows.Forms.Timer();
                autoStopTimer.Interval = rand.Next(2000, 5000);
                autoStopTimer.Tick += (_, _) =>
                {
                    autoStopTimer.Stop();
                    reel.StopSpin();

                    spinButton.Enabled = true;
                    spinButton.Text = "Крутить";

                    if (MessageBox.Show($"Выпало: {reel.GetCurrentItem()}\n\nХотите попробовать ещё раз?",
                        "Результат", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        reel.StartSpin();
                        spinButton.Enabled = false;
                        spinButton.Text = "Крутится...";
                        autoStopTimer.Start();
                    }
                };
                autoStopTimer.Start();
            };

            this.Controls.Add(reel);
            this.Controls.Add(spinButton);
        }
    }

    // Контрол для рулетки
    public class SlotReel : Control
    {
        private List<string> items;
        private int currentIndex;
        private float offsetY;
        private float speed;
        private System.Windows.Forms.Timer animationTimer = null!;
        private bool isSpinning;
        private bool isDarkMode;
        private static readonly Random rand = new Random();
        private float initialSpeed = 15f;

        public SlotReel(List<string> source, bool darkMode)
        {
            items = source;
            isDarkMode = darkMode;
            currentIndex = rand.Next(items.Count);
            DoubleBuffered = true;

            animationTimer = new System.Windows.Forms.Timer { Interval = 16 };
            animationTimer.Tick += (s, e) =>
            {
                if (isSpinning)
                {
                    offsetY += speed;

                    if (offsetY >= Font.Height)
                    {
                        offsetY = 0;
                        currentIndex = (currentIndex + 1) % items.Count;
                    }

                    if (speed > 0.3f)
                    {
                        speed *= 0.97f;
                    }
                    else
                    {
                        isSpinning = false;
                        offsetY = 0;
                        animationTimer.Stop();
                    }

                    Invalidate();
                }
            };
        }

        public void StartSpin()
        {
            currentIndex = rand.Next(items.Count);
            isSpinning = true;
            speed = initialSpeed;
            animationTimer.Start();
        }

        public void StopSpin()
        {
            isSpinning = false;
            speed = 0;
            offsetY = 0;
            Invalidate();
            animationTimer.Stop();
        }

        public string GetCurrentItem() => items[currentIndex];

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

            float yCenter = Height / 2f;
            float lineHeight = Font.Height;

            for (int i = -1; i <= 1; i++)
            {
                int idx = (currentIndex + i + items.Count) % items.Count;
                float y = yCenter + (i * lineHeight) - offsetY;

                Color color = isDarkMode ? Color.White : Color.Black;
                if (i != 0)
                    color = Color.FromArgb(100, color);

                using var brush = new SolidBrush(color);
                e.Graphics.DrawString(items[idx], Font, brush,
                    Width / 2 - e.Graphics.MeasureString(items[idx], Font).Width / 2, y);
            }
        }
    }
}