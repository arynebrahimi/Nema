using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NemaApp
{
    class MainForm : Form
    {
        DataGridView grid = new DataGridView();
        PictureBox cover = new PictureBox();
        TextBox key = new TextBox();
        Label status = new Label();
        FlowLayoutPanel top = new FlowLayoutPanel(), bottom = new FlowLayoutPanel();
        TmdbClient online = new TmdbClient();
        bool busy = false;
        Color ink = Color.FromArgb(25, 34, 52), mint = Color.FromArgb(92, 228, 190);
        Button Add(FlowLayoutPanel panel, string title, Action action, bool primary = false)
        {
            Button b = new Button
            {
                Text = title, AutoSize = true, Height = 38, Padding = new Padding(5, 3, 5, 3), FlatStyle = FlatStyle.Flat, BackColor = primary ? mint : Color.FromArgb(50,
                63, 86), ForeColor = primary ? ink : Color.White
            };
            b.FlatAppearance.BorderSize = 0;
            b.Click += delegate
            {
                try
                {
                    grid.EndEdit();
                    action();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Nema");
                }
            };
            panel.Controls.Add(b);
            return b;
        }

        FlowLayoutPanel tools = new FlowLayoutPanel();
        List<Action> labels = new List<Action>();
        Button Btn(FlowLayoutPanel p, string fa, string en, Action click, bool primary = false)
        {
            Button b = Add(p, Preferences.T(fa, en), click, primary);
            labels.Add(() => b.Text = Preferences.T(fa, en));
            return b;
        }

        void Translate()
        {
            foreach (var a in labels) a();
            grid.RightToLeft = Preferences.English ? RightToLeft.No : RightToLeft.Yes;
            foreach (FlowLayoutPanel p in new[]
            {
                top, bottom, tools
            }) p.FlowDirection = Preferences.English ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
            string[] names = (Preferences.English ? "Use|Title|Year|TV|Season|Status|Path" : "اعمال|عنوان|سال|سریال|فصل|وضعیت|مسیر").Split('|');
            for (int i = 0; i < names.Length; i++) grid.Columns[i].HeaderText = names[i];
            status.TextAlign = Preferences.English ? ContentAlignment.MiddleLeft : ContentAlignment.MiddleRight;
            Preview();
        }

        void LockUI(bool on)
        {
            busy = on;
            tools.Enabled = top.Enabled = bottom.Enabled = grid.Enabled = cover.Parent.Enabled = !on;
        }

        void SaveKey()
        {
            if (key.Text.Trim() == "")
            {
                MessageBox.Show(Preferences.T("ابتدا توکن را وارد کنید", "Enter a token first"));
                return;
            }
            Preferences.Save(key.Text.Trim());
            status.Text = Preferences.T("توکن برای این حساب ویندوز ذخیره شد", "Token saved for this Windows account");
        }

        void Forget()
        {
            Preferences.Save("");
            key.Clear();
            status.Text = Preferences.T("توکن حذف شد", "Saved token removed");
        }

        DataGridViewRow Insert(Media m)
        {
            int i = grid.Rows.Add(true, m.Title, m.Year, m.TV, m.Season, m.Status, m.Dir);
            grid.Rows[i].Tag = m;
            return grid.Rows[i];
        }

        async void LoadDirs(string[] dirs, bool batch = false)
        {
            if (busy) return;
            LockUI(true);
            try
            {
                status.Text = Preferences.T("در حال بررسی پوشه‌ها…", "Scanning folders…");
                LibraryScanner scan = new LibraryScanner();
                await Task.Run(delegate
                {
                    foreach (string dir in dirs)
                    {
                        if (batch) scan.Collection(dir);
                        else scan.Single(dir);
                    }
                });
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (DataGridViewRow row in grid.Rows) seen.Add(((Media) row.Tag).Dir);
                List<DataGridViewRow> added = new List<DataGridViewRow>();
                foreach (Media m in scan.Rows) if (seen.Add(m.Dir)) added.Add(Insert(m));
                LockUI(false);
                Preview();
                string info = Preferences.T("ردیف جدید ", "New rows: ") + added.Count + Preferences.T("   |   ردشده ", "   |   Skipped: ") +
                scan.Skipped;
                status.Text = info;
                if (batch && added.Count > 0 && key.Text.Trim() != "" && MessageBox.Show(info + "\n" + Preferences.T("برای همین ردیف‌های جدید، اولین نتیجهٔ TMDB را بگیرم و پوستر و آیکون را اعمال کنم؟ برای بررسی فهرست قبل از اعمال، خیر را بزنید.",
                "Fetch the first TMDB match and apply posters and icons to these new rows? Choose No to review first."),
                "Nema", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                {
                    Run(3, added.ToArray());
                    return;
                }
            }
            catch (Exception e)
            {
                MessageBox.Show(e.Message);
            }
            finally
            {
                if (!processing) LockUI(false);
            }
        }

        bool processing;
        async void FindShow()
        {
            string token = key.Text.Trim();
            if (token == "")
            {
                MessageBox.Show(Preferences.T("ابتدا توکن را وارد کنید", "Enter a token first"));
                return;
            }
            using (Form dialog = new Form
            {
                Text = Preferences.T("ساخت سریال", "Create series"), Font = Font, ClientSize = new Size(650, 405), StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false
            })
            {
                TextBox term = new TextBox
                {
                    Left = 18, Top = 20, Width = 480
                };
                Button search = new Button
                {
                    Text = Preferences.T("جست‌وجو", "Search"), Left = 510, Top = 16, Width = 122, Height = 34
                };
                ListBox matches = new ListBox
                {
                    Left = 18, Top = 66, Width = 614, Height = 225, HorizontalScrollbar = true
                };
                CheckBox specials = new CheckBox
                {
                    Left = 18, Top = 300, Width = 400, Checked = true, Text = Preferences.T("شامل قسمت‌های ویژه (فصل صفر)", "Include specials (Season 00)")
                };
                Button create = new Button
                {
                    Text = Preferences.T("انتخاب مقصد و ساخت", "Choose destination"), Left = 386, Top = 348, Width = 246, Height = 39,
                    Enabled = false, DialogResult = DialogResult.OK
                };
                Label hint = new Label
                {
                    Left = 18, Top = 355, Width = 362, Text = Preferences.T("نام سریال را وارد کنید", "Enter a series title")
                };
                dialog.Controls.AddRange(new Control[]
                {
                    term, search, matches, specials, create, hint
                });
                dialog.AcceptButton = search;
                TmdbClient.Hit[] hits = null;
                term.TextChanged += delegate
                {
                    matches.Items.Clear();
                    create.Enabled = false;
                };
                matches.SelectedIndexChanged += delegate
                {
                    create.Enabled = matches.SelectedIndex >= 0;
                };
                search.Click += async delegate
                {
                    string q = term.Text.Trim();
                    if (q == "") return;
                    matches.Items.Clear();
                    term.Enabled = search.Enabled = create.Enabled = false;
                    hint.Text = "…";
                    try
                    {
                        hits = await Task.Run(() => online.Search(q, token));
                        foreach (var hit in hits) matches.Items.Add(hit.name + "   •   " + hit.first_air_date + "   #" + hit.id);
                        hint.Text = hits.Length == 0 ? Preferences.T("نتیجه‌ای نبود", "No results") : Preferences.T("سریال را انتخاب کنید",
                        "Select a series");
                    }
                    catch
                    {
                        hint.Text = Preferences.T("اتصال و توکن را بررسی کنید", "Check connection and token");
                    }
                    finally
                    {
                        term.Enabled = search.Enabled = true;
                    }
                };
                dialog.FormClosing += (s, e) =>
                {
                    if (!search.Enabled) e.Cancel = true;
                };
                if (dialog.ShowDialog(this) != DialogResult.OK || matches.SelectedIndex < 0) return;
                int id = hits[matches.SelectedIndex].id;
                using (var picker = new FolderBrowserDialog
                {
                    Description = Preferences.T("پوشهٔ مقصد", "Select a destination folder")
                })
                {
                    if (picker.ShowDialog() != DialogResult.OK) return;
                    LockUI(true);
                    try
                    {
                        status.Text = Preferences.T("دریافت فصل‌ها…", "Fetching seasons…");
                        var show = await Task.Run(() => online.Details(id, token));
                        var plan = TmdbClient.Plan(show, picker.SelectedPath, specials.Checked);
                        string root = plan[0].Dir;
                        if (Directory.Exists(root) || File.Exists(root)) throw new IOException(Preferences.T("این مسیر وجود دارد. از اسکن مجموعه استفاده کنید.\n",
                        "Already exists. Use Scan library.\n") + root);
                        if (MessageBox.Show(root + "\n" + Preferences.T("تعداد پوشه‌های فصل‌ ", "Season folders: ") + (plan.Count - 1) +
                        "\n" + Preferences.T("ساخت و اعمال پوستر و آیکون؟", "Create folders and apply posters and icons?"), "Nema",
                        MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                        if ((File.GetAttributes(picker.SelectedPath) & FileAttributes.ReparsePoint) != 0) throw new IOException(Preferences.T("مقصد پیوند است",
                        "Destination is a link"));
                        var added = new List<DataGridViewRow>();
                        foreach (var item in plan)
                        {
                            if (Directory.Exists(item.Dir)) throw new IOException(Preferences.T("پوشه از قبل وجود دارد", "Folder already exists"));
                            Directory.CreateDirectory(item.Dir);
                            added.Add(Insert(item));
                        }
                        grid.CurrentCell = added[0].Cells[1];
                        LockUI(false);
                        Run(3, added.ToArray());
                    }
                    catch (WebException)
                    {
                        MessageBox.Show(Preferences.T("اتصال و توکن را بررسی کنید", "Check connection and token"));
                    }
                    catch (Exception e)
                    {
                        MessageBox.Show(e.Message);
                    }
                    finally
                    {
                        if (!processing)
                        {
                            LockUI(false);
                            Preview();
                        }
                    }
                }
            }
        }

        internal MainForm()
        {
            Text = "نما    |    Nema 1.2";
            Font = new Font("Segoe UI", 10);
            BackColor = ink;
            ForeColor = Color.White;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1240, 765);
            MinimumSize = new Size(1050, 680);
            AutoScaleMode = AutoScaleMode.Font;
            top.Dock = DockStyle.Top;
            top.Height = 65;
            top.Padding = new Padding(9);
            top.FlowDirection = FlowDirection.RightToLeft;
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 65;
            bottom.Padding = new Padding(9);
            bottom.FlowDirection = FlowDirection.RightToLeft;
            tools.Dock = DockStyle.Top;
            tools.Height = 62;
            tools.Padding = new Padding(9, 6, 9, 6);
            foreach (var panel in new[]
            {
                top, bottom, tools
            })
            {
                panel.AutoSize = true;
                panel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            }
            Btn(top, "＋ افزودن پوشه", "Add folder", () => Pick(false));
            Btn(top, "اسکن مجموعه سریال‌ها", "Scan TV library", () => Pick(true), true);
            Btn(top, "ساخت سریال", "Create series", FindShow, true);
            Btn(top, "انتخاب همه", "Select all", () => SelectRows(true));
            Btn(top, "لغو انتخاب", "Select none", () => SelectRows(false));
            Btn(top, "پاک کردن فهرست", "Clear list", () =>
            {
                grid.Rows.Clear();
                Preview();
            });
            Btn(top, "English", "فارسی", () =>
            {
                Preferences.Language(!Preferences.English);
                Translate();
            });
            Btn(top, "راهنما", "Help", () => MessageBox.Show(Preferences.T("برای پوشهٔ مادر سریال‌ها اسکن مجموعه را انتخاب کنید. نتیجهٔ اول خودکار است. برای بررسی دستی، تأیید را رد کنید، فهرست را ویرایش و جست‌وجو در TMDB را بزنید. ذخیرهٔ توکن اختیاری است.",
            "Use Scan TV library for a parent folder. Automatic processing uses the first match. Choose No to edit the list and use TMDB lookup before applying. Saving your token is optional.") +
            "\n\nThis product uses the TMDB API but is not endorsed or certified by TMDB.", "Nema"));
            Btn(tools, "تست اتصال", "Test connection", CheckToken);
            Btn(tools, "ذخیره توکن", "Save token", SaveKey);
            Btn(tools, "حذف توکن", "Forget token", Forget);
            Btn(bottom, "اعمال پوستر و آیکون", "Apply posters & icons", () => Run(1), true);
            Btn(bottom, "بازگردانی", "Restore", () => Run(2));
            Btn(bottom, "ذخیره پوستر", "Export PNG", Export);
            Btn(bottom, "جست‌وجو در TMDB", "TMDB lookup", () => Run(0));
            key.TextChanged += delegate
            {
                online.ResetSearch();
            };
            key.Width = 210;
            key.UseSystemPasswordChar = true;
            key.Margin = new Padding(6, 9, 5, 0);
            tools.Controls.Add(key);
            tools.Controls.Add(new Label
            {
                Text = "TMDB Token / Key", AutoSize = true, Margin = new Padding(4, 11, 4, 0)
            });
            status.Dock = DockStyle.Bottom;
            status.Height = 36;
            status.TextAlign = ContentAlignment.MiddleRight;
            status.Padding = new Padding(12, 0, 12, 0);
            status.ForeColor = mint;
            status.Text = "پوشه‌های فیلم و سریال را اینجا بکشید یا از دکمه‌های بالا استفاده کنید";
            Panel left = new Panel
            {
                Dock = DockStyle.Left, Width = 285, Padding = new Padding(12)
            };
            FlowLayoutPanel buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom, Height = 54
            };
            Btn(buttons, "تصویر دلخواه", "Choose image", () => Choose(true));
            Btn(buttons, "طرح خودکار", "Generate", () => Choose(false));
            cover.SizeMode = PictureBoxSizeMode.Zoom;
            cover.Dock = DockStyle.Fill;
            left.Controls.Add(cover);
            left.Controls.Add(buttons);
            grid.Dock = DockStyle.Fill;
            grid.BackgroundColor = Color.FromArgb(33, 43, 64);
            grid.BorderStyle = BorderStyle.None;
            grid.RightToLeft = RightToLeft.Yes;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.RowHeadersVisible = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.DefaultCellStyle.ForeColor = ink;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(24, 111, 113);
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(234, 241, 247);
            grid.RowTemplate.Height = 39;
            grid.ColumnHeadersHeight = 39;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.Columns.Add(new DataGridViewCheckBoxColumn
            {
                HeaderText = "اعمال", FillWeight = 47
            });
            grid.Columns.Add("title", "عنوان");
            grid.Columns[1].FillWeight = 180;
            grid.Columns.Add("year", "سال");
            grid.Columns[2].FillWeight = 67;
            grid.Columns.Add(new DataGridViewCheckBoxColumn
            {
                HeaderText = "سریال", FillWeight = 60
            });
            grid.Columns.Add("season", "فصل");
            grid.Columns[4].FillWeight = 55;
            grid.Columns.Add("result", "وضعیت");
            grid.Columns[5].FillWeight = 175;
            grid.Columns[5].ReadOnly = true;
            grid.Columns.Add("path", "مسیر");
            grid.Columns[6].FillWeight = 190;
            grid.Columns[6].ReadOnly = true;
            foreach (DataGridViewColumn col in grid.Columns) col.SortMode = DataGridViewColumnSortMode.NotSortable;
            grid.CurrentCellChanged += delegate
            {
                Preview();
            };
            grid.CellEndEdit += delegate
            {
                Preview();
            };
            grid.CurrentCellDirtyStateChanged += delegate
            {
                if (grid.IsCurrentCellDirty && grid.CurrentCell is DataGridViewCheckBoxCell)
                {
                    grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
                    Preview();
                }
            };
            Controls.Add(grid);
            Controls.Add(left);
            Controls.Add(status);
            Controls.Add(bottom);
            Controls.Add(tools);
            Controls.Add(top);
            Translate();
            try
            {
                key.Text = Preferences.Read();
            }
            catch
            {
                status.Text = Preferences.T("توکن ذخیره‌شده خوانده نشد", "Could not load token");
            }
            AllowDrop = true;
            DragEnter += (s, e) =>
            {
                if (!busy && e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
            };
            DragDrop += (s, e) =>
            {
                if (!busy) LoadDirs((string[]) e.Data.GetData(DataFormats.FileDrop));
            };
            FormClosing += (s, e) =>
            {
                if (busy) e.Cancel = true;
                else online.Clear();
            };
        }

        void SelectRows(bool yes)
        {
            foreach (DataGridViewRow row in grid.Rows) row.Cells[0].Value = yes;
        }

        void Pick(bool batch)
        {
            using (var f = new FolderBrowserDialog
            {
                ShowNewFolderButton = false, Description = batch ? Preferences.T("پوشهٔ مجموعه را انتخاب کنید", "Choose the parent folder of your TV library") : Preferences.T("پوشهٔ یک فیلم یا سریال را انتخاب کنید",
                "Choose a movie or series folder")
            })
            {
                if (f.ShowDialog() == DialogResult.OK) LoadDirs(new[]
                {
                    f.SelectedPath
                }, batch);
            }
        }

        static Media Read(DataGridViewRow row)
        {
            Media m = (Media) row.Tag;
            string edited = Convert.ToString(row.Cells[1].Value).Trim();
            if (edited != m.Title || Media.Digits(Convert.ToString(row.Cells[2].Value).Trim()) != m.Year || !Convert.ToBoolean(row.Cells[3].Value)) m.Id = 0;
            m.Title = edited;
            m.Year = Media.Digits(Convert.ToString(row.Cells[2].Value).Trim());
            m.Season = Media.Digits(Convert.ToString(row.Cells[4].Value).Trim());
            m.TV = (bool) row.Cells[3].Value || m.Season != "";
            if (m.Title == "" || !Regex.IsMatch(m.Year, @"^([0-9]{4})?$") || !Regex.IsMatch(m.Season, @"^[0-9]{0,3}$")) throw new Exception(Preferences.T("عنوان، سال یا فصل را اصلاح کنید",
            "Check title, year and season"));
            return m;
        }

        void Preview()
        {
            if (busy) return;
            Image old = cover.Image;
            cover.Image = null;
            if (old != null) old.Dispose();
            if (grid.CurrentRow == null || grid.CurrentRow.Tag == null)
            {
                status.Text = Preferences.T("پوشه‌های فیلم و سریال را اینجا بکشید", "Drop movie or series folders here");
                return;
            }
            try
            {
                Media m = Read(grid.CurrentRow);
                cover.Image = PosterRenderer.Draw(m);
                status.Text = grid.Rows.Count + "   |   " + m.Dir;
            }
            catch (Exception e)
            {
                status.Text = e.Message;
            }
        }

        void Choose(bool custom)
        {
            if (grid.CurrentRow == null) return;
            Media m = Read(grid.CurrentRow);
            if (custom) using (var f = new OpenFileDialog
            {
                Filter = "Image|*.jpg;*.jpeg;*.png"
            })
            {
                if (f.ShowDialog() != DialogResult.OK) return;
                m.Art = f.FileName;
            }
            else m.Art = null;
            grid.CurrentRow.Cells[5].Value = custom ? Preferences.T("تصویر دلخواه", "Custom image") : Preferences.T("طرح خودکار",
            "Generated");
            Preview();
        }

        void Export()
        {
            if (grid.CurrentRow == null) return;
            using (Bitmap b = PosterRenderer.Draw(Read(grid.CurrentRow))) using (var dlg = new SaveFileDialog
            {
                Filter = "PNG|*.png", FileName = "Poster.png"
            })
            {
                if (dlg.ShowDialog() == DialogResult.OK) b.Save(dlg.FileName, ImageFormat.Png);
            }
        }

        async void CheckToken()
        {
            string raw = key.Text.Trim();
            if (raw == "")
            {
                MessageBox.Show(Preferences.T("توکن یا کلید TMDB را وارد کنید", "Enter a TMDB token or key"));
                return;
            }
            if (busy) return;
            LockUI(true);
            status.Text = Preferences.T("در حال بررسی اتصال به TMDB", "Testing TMDB connection");
            try
            {
                await Task.Run(() => TmdbClient.CheckCredentials(raw));
                status.Text = Preferences.T("اتصال برقرار شد و TMDB اطلاعات ورود را تأیید کرد", "TMDB connection verified");
            }
            catch (WebException e)
            {
                using (HttpWebResponse response = e.Response as HttpWebResponse)
                {
                    status.Text = response != null && response.StatusCode == HttpStatusCode.Unauthorized ? Preferences.T("توکن یا کلید پذیرفته نشد",
                    "Token or key rejected") : Preferences.T("اتصال به TMDB انجام نشد. شبکه را بررسی کنید", "Cannot reach TMDB. Check your connection");
                }
            }
            catch (FormatException)
            {
                status.Text = Preferences.T("قالب یا اعتبار توکن را بررسی کنید", "Check the token format or validity");
            }
            catch (Exception)
            {
                status.Text = Preferences.T("پاسخ TMDB قابل بررسی نبود", "Could not verify the TMDB response");
            }
            finally
            {
                LockUI(false);
            }
        }

        async void Run(int mode, DataGridViewRow[] subset = null)
        {
            if (busy) return;
            string token = key.Text.Trim();
            if (mode == 0 && token == "")
            {
                MessageBox.Show(Preferences.T("توکن یا کلید TMDB را وارد کنید", "Enter a TMDB token or key"));
                return;
            }
            var rows = subset ?? grid.Rows.Cast<DataGridViewRow>().Where(r => Convert.ToBoolean(r.Cells[0].Value)).ToArray();
            if (rows.Length == 0)
            {
                MessageBox.Show(Preferences.T("حداقل یک ردیف را انتخاب کنید", "Select at least one row"));
                return;
            }
            if ((mode == 1 || mode == 2) && MessageBox.Show((mode == 1 ? Preferences.T("تغییر آیکون", "Apply posters and icons") : Preferences.T("بازگردانی آیکون",
            "Restore icons")) + Preferences.T(" برای ", " for ") + rows.Length + Preferences.T(" پوشه؟", " folders?"),
            "Nema", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            processing = true;
            LockUI(true);
            int ok = 0, i = 0;
            try
            {
                foreach (var row in rows)
                {
                    status.Text = (++ i) + " / " + rows.Length + "   " + row.Cells[1].Value;
                    try
                    {
                        Media m = mode == 2 ? (Media) row.Tag : Read(row);
                        await Task.Run(delegate
                        {
                            if (mode == 0) online.Lookup(m, token);
                            else if (mode == 2) FolderIcon.Change(m.Dir, null);
                            else
                            {
                                if (mode == 3)
                                {
                                    try
                                    {
                                        online.Lookup(m, token);
                                        m.Status = Preferences.T("اعمال شد • ", "Applied • ") + m.Status;
                                    }
                                    catch (KeyNotFoundException)
                                    {
                                        m.Status = Preferences.T("بدون تطابق، طرح محلی", "No match, local art");
                                    }
                                    catch (WebException)
                                    {
                                        if (m.Id == 0) throw;
                                        m.Status = Preferences.T("خطای تصویر، طرح محلی", "Image failed, local art");
                                    }
                                }
                                using (Bitmap b = PosterRenderer.Draw(m)) FolderIcon.Change(m.Dir, b);
                            }
                        });
                        row.Cells[2].Value = m.Year;
                        row.Cells[5].Value = mode == 3 ? m.Status : mode == 0 ? m.Status : mode != 2 ? Preferences.T("اعمال شد", "Applied") : Preferences.T("بازگردانی شد",
                        "Restored");
                        ok++;
                    }
                    catch (Exception ex)
                    {
                        row.Cells[5].Value = ex is WebException ? Preferences.T("خطای شبکه یا توکن", "Network or token error") : ex.Message;
                    }
                }
            }
            finally
            {
                processing = false;
                LockUI(false);
                Preview();
                status.Text = Preferences.T("موفق ", "Succeeded: ") + ok + Preferences.T("   |   خطا ", "   |   Failed: ") +
                (rows.Length - ok) + (mode == 1 || mode == 3 ? Preferences.T("   |   برای تازه‌سازی پوشه F5 بزنید", "   |   Press F5 in Explorer to refresh") : "");
            }
        }
    }
}
