using GamepadBridge.Core;
using Microsoft.Win32;
using System.Diagnostics;

namespace GamepadBridge;

internal sealed class Form1 : Form
{
    private bool ps2Layout;
    private string[] LayoutSlots => ps2Layout ? OutputModel.DS3.Slots : model.Slots;
    private OutputModel model = OutputModel.Xbox;
    private static readonly string ModelPath = Path.Combine(Program.Data,"output-model.txt");
    private static readonly string ProfilePath = Path.Combine(Program.Data, "dragonrise.json");
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private readonly ControllerView controller = new() { Width = 640, Height = 300 };
    private readonly Sdl input;
    private readonly NotifyIcon tray;
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 16 };
    private readonly Label status = new() { AutoSize = true };
    private readonly Label live = new() { AutoSize = true, Font = new("Consolas", 11) };
    private readonly Label note = new() { AutoSize = true };
    private readonly DataGridView axes = new();
    private readonly DataGridView buttons = new();
    private readonly Button calibrate = new() { Text = "Calibrar eixos", AutoSize = true };
    private readonly Label summary = new() { AutoSize = true, Padding = new Padding(0,12,0,12) };
    private readonly Label outputStatus = Studio.Caption("");
    private readonly AxisMeter meters = new();
    private readonly ToolTip tips = new();
    private Profile profile = Profile.Default();
    private Raw raw = Raw.Neutral;
    private bool closing;
    private readonly ControllerView mappingPad = new() { Width = 640, Height = 270 };
    private Form? capturePrompt;
    private int captureRow = -1;
    private bool[] previous = [];
    private (int[] Min, int[] Center, int[] Max)? calibration;
    private bool virtualRequested;
    private VirtualPad? output;
    private readonly StudioSwitch virtualBox = new() { Text = "Saída virtual (USB/IP)" };

    public Form1(Sdl input)
    {
        this.input = input;
        Text = "Gamepad Bridge";
        Font = new("Segoe UI", 10);
        BackColor = Studio.Canvas;
        ForeColor = Color.Gainsboro;
        MinimumSize = new(690, 640);
        Size = new(790, 700);
        StartPosition = FormStartPosition.CenterScreen;
        Size = new(1090,790);
        MinimumSize = new(860,610);
        using var iconStream = typeof(Form1).Assembly.GetManifestResourceStream("studio.ico")!;
        using var sourceIcon = new Icon(iconStream,32,32);
        Icon = (Icon)sourceIcon.Clone();
        var sidebar = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 204, BackColor = Color.FromArgb(17,25,38),
            Padding = new Padding(12,24,12,0), FlowDirection = FlowDirection.TopDown, WrapContents = false };
        var content = new Panel { Dock = DockStyle.Fill };
        Controls.Add(content);
        Controls.Add(sidebar);
        var brand = new PictureBox { Image = Icon?.ToBitmap(), SizeMode = PictureBoxSizeMode.Zoom,
            Width=44, Height=44, Margin=new Padding(8,2,0,6) };
        sidebar.Controls.Add(brand);
        sidebar.Controls.Add(new Label { Text = "Gamepad Bridge", ForeColor = Color.WhiteSmoke, AutoSize = true,
            Font = new("Segoe UI Semibold",14), Margin = new Padding(7,0,0,26) });
        string[] glyphs = ["\uE80F","\uE7FC","\uE8FD","\uE9E9","\uE9D9","\uE713"];
        var pages = new List<(Button Nav, FlowLayoutPanel Page)>();
        void ShowPage(int index)
        {
            captureRow = -1;
            foreach (var (nav,page) in pages)
            {
                bool selected = page == pages[index].Page;
                page.Visible = selected;
                nav.BackColor = selected ? Color.FromArgb(31,58,74) : sidebar.BackColor;
                nav.ForeColor = selected ? Studio.Accent : Studio.Muted;
                nav.Tag = selected;
                nav.Invalidate();
            }
        }
        FlowLayoutPanel Page(string name)
        {
            int index = pages.Count;
            var nav = ActionButton(name, () => ShowPage(index));
            nav.Size = new(174,44);
            nav.Padding = new Padding(38,2,0,2);
            nav.Paint += (_, e) =>
            {
                using var iconFont = new Font("Segoe MDL2 Assets",13);
                TextRenderer.DrawText(e.Graphics,glyphs[index],iconFont,new Point(12,13),nav.ForeColor);
                if (nav.Tag is true) { using var bar = new SolidBrush(Studio.Accent); e.Graphics.FillRectangle(bar,1,10,3,24); }
            };
            nav.AutoSize = false;
            nav.TextAlign = ContentAlignment.MiddleLeft;
            sidebar.Controls.Add(nav);
            var page = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = false,
                FlowDirection = FlowDirection.TopDown, Padding = new Padding(22), Visible = false };
            content.Controls.Add(page);
            page.Controls.Add(new Label { Text = name, Font = new("Segoe UI",21,FontStyle.Bold), AutoSize = true,
                Margin = new Padding(2,2,0,18) });
            pages.Add((nav,page));
            return page;
        }
        var dashboard = Page("Visão geral");
        var devices = Page("Dispositivos");
        var mapping = Page("Mapeamento");
        var calibrationPage = Page("Calibração");
        var diagnostics = Page("Diagnóstico");
        var options = Page("Configurações");
        StudioCard Card(FlowLayoutPanel page,string caption,params Control[] items)
        {
            var card = new StudioCard();
            card.Controls.Add(Studio.Caption(caption));
            card.Controls.AddRange(items);
            page.Controls.Add(card);
            void Fit()
            {
                int width = Math.Max(350,page.ClientSize.Width-page.Padding.Horizontal-22);
                card.MaximumSize = new Size(width,0);
                card.MinimumSize = new Size(width,0);
                foreach(Control item in items)
                    if(item is ControllerView or DataGridView or AxisMeter) item.Width=width-50;
            }
            page.SizeChanged += (_,_)=>Fit();
            Fit();
            return card;
        }
        FlowLayoutPanel Row(params Control[] items)
        {
            var row=new FlowLayoutPanel { AutoSize=true, BackColor=Studio.Panel, WrapContents=true, Margin=Padding.Empty };
            row.Controls.AddRange(items);
            return row;
        }
        var edit = ActionButton("Editar mapeamento   →", () => ShowPage(2));
        edit.BackColor = Studio.Accent;
        edit.ForeColor = Studio.Canvas;
        tips.SetToolTip(edit,"Escolha o botão virtual e pressione o botão físico correspondente.");
        controller.BackColor = Studio.Panel;
        mappingPad.BackColor = Studio.Panel;
        Card(dashboard,"Controle em tempo real",controller);
        summary.Padding=new Padding(8,5,8,5);
        outputStatus.Padding=summary.Padding;
        summary.BackColor=outputStatus.BackColor=Color.FromArgb(35,49,64);
        if (File.Exists(ModelPath)) Safe(()=>model=OutputModel.Find(File.ReadAllText(ModelPath).Trim()));
        var layoutPath=Path.Combine(Program.Data,"visual-layout.txt");
        if(File.Exists(layoutPath)) Safe(()=>ps2Layout=File.ReadAllText(layoutPath).Trim()=="ps2");
        var choices=new FlowLayoutPanel { AutoSize=true, WrapContents=true, BackColor=Studio.Panel };
        var layoutChoice=new StudioSwitch { Text="Usar layout físico DualShock 2 (PS2)", Checked=ps2Layout };
        var modelButtons=new Dictionary<OutputModel,Button>();
        void RefreshModels()
        {
            controller.SetModel(model,ps2Layout);
            mappingPad.SetModel(model,ps2Layout);
            foreach(var pair in modelButtons)
            {
                bool active=pair.Key==model;
                pair.Value.BackColor=active?Studio.Accent:Studio.Line;
                pair.Value.ForeColor=active?Studio.Canvas:Color.WhiteSmoke;
                string generation=pair.Key==OutputModel.Xbox ? "" : pair.Key==OutputModel.DS3 ? "  ·  PS3" : pair.Key==OutputModel.DS4 ? "  ·  PS4" : "  ·  PS5";
                pair.Value.Text=(active?"✓  ":"")+pair.Key.Name+generation;
            }
            for(int i=0;i<buttons.Rows.Count;i++) buttons.Rows[i].Cells[0].Value=BindingName(i);
        }
        foreach(var candidate in OutputModel.All)
        {
            var choice=ActionButton(candidate.Name,()=>Safe(() =>
            {
                if(candidate==model) return;
                try
                {
                    var old=output;
                    output=null;
                    old?.Dispose();
                    string temporary=ModelPath+".tmp";
                    File.WriteAllText(temporary,candidate.Id);
                    File.Move(temporary,ModelPath,true);
                    model=candidate;
                    note.Text=$"Saída selecionada: {model.Name} · {model.UsbId}";
                }
                catch { virtualBox.Checked=false; throw; }
                finally { RefreshModels(); }
            }));
            modelButtons.Add(candidate,choice);
            choices.Controls.Add(choice);
            string generation=candidate==OutputModel.Xbox?"Xbox 360":candidate==OutputModel.DS3?"PS3":candidate==OutputModel.DS4?"PS4":"PS5";
            tips.SetToolTip(choice,$"{generation} · Perfil disponível · USB/IP · {candidate.UsbId}");
        }
        layoutChoice.CheckedChanged+=(_,_)=>Safe(()=>
        {
            File.WriteAllText(layoutPath,layoutChoice.Checked?"ps2":"automatic");
            ps2Layout=layoutChoice.Checked;
            RefreshModels();
        });
        RefreshModels();
        Card(dashboard,"Saída virtual apresentada ao Windows",choices,Row(outputStatus,summary));
        Card(dashboard,"Layout de mapeamento",layoutChoice,edit);
        Card(devices,"Entrada física   /   USB HID",status);
        Card(devices,"Saída virtual   /   USB/IP",virtualBox);
        live.BackColor=Studio.Panel; live.ForeColor=Studio.Accent;
        Card(diagnostics,"Leitura de entrada",live);
        Card(diagnostics,"Ferramentas",Row(ActionButton("Abrir logs", OpenLogs),
            ActionButton("Roteiro de teste", () => Safe(() => Process.Start(new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "TESTE.txt")) { UseShellExecute = true })))));
        Card(calibrationPage,"Resposta dos analógicos",meters);
        var zoneLabel = Studio.Caption("Zona morta do eixo selecionado");
        var zone = new TrackBar { Width=300, Minimum=0, Maximum=32766, TickStyle=TickStyle.None,
            BackColor=Studio.Panel, SmallChange=64, LargeChange=512 };
        zone.Scroll += (_,_) =>
        {
            if(axes.CurrentRow is { } row) row.Cells[5].Value=zone.Value;
            zoneLabel.Text=$"Zona morta   ·   {axes.CurrentRow?.Cells[0].Value}   ·   {zone.Value}";
        };
        void SyncZone()
        {
            if(axes.CurrentRow is not { } row || !int.TryParse(row.Cells[5].Value?.ToString(),out int value)) return;
            zone.Value=Math.Clamp(value,zone.Minimum,zone.Maximum);
            zoneLabel.Text=$"Zona morta   ·   {row.Cells[0].Value}   ·   {value}";
        }
        axes.SelectionChanged += (_,_)=>SyncZone();
        axes.CellValueChanged += (_,_)=>SyncZone();
        Card(calibrationPage,"Faixa de leitura e zona morta",
            Configure(axes,620,148,"Eixo","Índice","Mínimo","Centro","Máximo","Zona morta","Inverter"),
            zoneLabel,zone,Row(calibrate,ActionButton("Salvar ajustes", () => Apply(true))));
        tips.SetToolTip(calibrate,"Comece com os analógicos em repouso. Depois, mova-os até os limites.");
        Card(mapping,"Clique no botão do layout que deseja ajustar",mappingPad);
        mappingPad.Picked += BeginCapture;
        Configure(buttons, 620, 335, "Layout → saída", "Botão físico");
        buttons.ReadOnly = true;
        buttons.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        Card(mapping,"Associações do perfil",buttons);
        buttons.CellClick += (_, e) => BeginCapture(e.RowIndex);
        buttons.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; BeginCapture(buttons.CurrentCell?.RowIndex ?? -1); } };
        KeyPreview = true;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape && captureRow >= 0) { captureRow = -1; note.Text = "Captura cancelada."; } };
        Card(options,"Perfis de controle   /   JSON",Row(ActionButton("Importar perfil", Import),ActionButton("Exportar perfil", Export)));
        note.Dock = DockStyle.Bottom;
        note.AutoSize = false;
        note.Height = 42;
        note.Padding = new Padding(14,8,0,0);
        note.ForeColor = Color.Aquamarine;
        content.Controls.Add(note);
        note.BringToFront();
        ShowPage(0);
        virtualBox.CheckedChanged += ToggleVirtual;

        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        var startup = new StudioSwitch { Text = "Iniciar com o Windows na bandeja",
            Checked = key?.GetValue("GamepadBridge") is string };
        startup.CheckedChanged += (_, _) => Safe(() =>
        {
            using var writable = Registry.CurrentUser.CreateSubKey(RunKey);
            if (startup.Checked) writable.SetValue("GamepadBridge", $"\"{Application.ExecutablePath}\" --tray");
            else writable.DeleteValue("GamepadBridge", throwOnMissingValue: false);
        });
        Card(options,"Inicialização",startup);

        var menu = new ContextMenuStrip();
        menu.Items.Add("Abrir", null, (_, _) => RestoreWindow());
        menu.Items.Add("Sair", null, (_, _) => { closing = true; Close(); });
        tray = new NotifyIcon { Icon = Icon, Text = Text, Visible = true, ContextMenuStrip = menu };
        tray.DoubleClick += (_, _) => RestoreWindow();
        FormClosing += (_, e) =>
        {
            if (!closing && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
            }
        };
        FormClosed += (_, _) =>
        {
            tips.Dispose();
            timer.Dispose();
            StopOutput();
            tray.Dispose();
            menu.Dispose();
        };
        if (Environment.GetCommandLineArgs().Contains("--tray"))
            Shown += (_, _) => BeginInvoke(Hide);

        if (File.Exists(ProfilePath)) Safe(() => profile = Profile.Load(ProfilePath));
        Populate();
        calibrate.Click += (_, _) => Safe(Calibrate);
        input.Changed += Program.Log;
        timer.Tick += (_, _) => TickInput();
        timer.Start();
        Program.Log("Gamepad Bridge iniciado");
    }

    private string BindingName(int i) => LayoutSlots[i]==model.Slots[i] ? LayoutSlots[i] : $"{LayoutSlots[i]} → {model.Slots[i]}";

    private void BeginCapture(int slot)
    {
        if (slot < 0 || capturePrompt is not null) return;
        if (!input.Connected) { note.Text = "Conecte o controle para mapear."; return; }
        captureRow = slot;
        previous = (bool[])raw.Buttons.Clone();
        string name = BindingName(slot);
        mappingPad.SelectSlot(slot);
        buttons.CurrentCell = buttons.Rows[slot].Cells[0];
        using var prompt = new Form
        {
            Text = $"Mapear {name}", BackColor = BackColor, ForeColor = ForeColor,
            Font = Font, ClientSize = new(380,156), StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false,
            ShowInTaskbar = false, Padding = new Padding(16)
        };
        var title = new Label { Text = $"{(ps2Layout?"DualShock 2":model.Name)}  ·  {name}", Dock = DockStyle.Top, Height = 42,
            Font = new Font(Font.FontFamily,16,FontStyle.Bold), ForeColor = Color.Aquamarine };
        var hint = new Label { Text = "Pressione o botão correspondente no controle USB.", Dock = DockStyle.Top, Height = 42 };
        var cancel = ActionButton("Cancelar", () => prompt.Close());
        cancel.Dock = DockStyle.Bottom;
        prompt.Controls.AddRange([hint,title,cancel]);
        prompt.CancelButton = cancel;
        capturePrompt = prompt;
        try { prompt.ShowDialog(this); }
        finally
        {
            capturePrompt = null;
            if (captureRow >= 0) note.Text = "Captura cancelada.";
            captureRow = -1;
            mappingPad.SelectSlot(-1);
        }
    }

    private static Button ActionButton(string title, Action action)
    {
        var button = new Button { Text = title, AutoSize = true, MinimumSize = new Size(0,36), UseVisualStyleBackColor = false };
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseDownBackColor = Color.SteelBlue;
        button.BackColor = Color.FromArgb(48,64,82);
        button.ForeColor = Color.WhiteSmoke;
        button.Padding = new Padding(8,3,8,3);
        button.Cursor = Cursors.Hand;
        button.Click += (_, _) => action();
        return button;
    }

    private static DataGridView Configure(DataGridView grid, int width, int height, params string[] columns)
    {
        grid.Size = new(width, height);
        grid.BackgroundColor = Color.FromArgb(34, 39, 48);
        grid.EnableHeadersVisualStyles = false;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.ColumnHeadersHeight = 30;
        grid.RowTemplate.Height = 26;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(27,37,51);
        grid.GridColor = Color.FromArgb(52,64,81);
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(44,57,74);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.WhiteSmoke;
        grid.DefaultCellStyle.BackColor = Color.FromArgb(31,40,53);
        grid.DefaultCellStyle.ForeColor = Color.WhiteSmoke;
        grid.DefaultCellStyle.SelectionBackColor = Color.Teal;
        grid.RowHeadersVisible = false;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        foreach (string column in columns)
        {
            if (column == "Inverter") grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = column });
            else grid.Columns.Add(column, column);
            grid.Columns[^1].SortMode = DataGridViewColumnSortMode.NotSortable;
        }
        grid.Columns[0].ReadOnly = true;
        return grid;
    }

    private void Populate()
    {
        axes.Rows.Clear();
        buttons.Rows.Clear();
        string[] names = ["LX", "LY", "RX", "RY"];
        for (int i = 0; i < names.Length; i++)
        {
            Axis axis = profile.Axes[i];
            axes.Rows.Add(names[i], axis.Index, axis.Min, axis.Center, axis.Max, axis.DeadZone, axis.Invert);
        }
        var slots = LayoutSlots;
        for (int i = 0; i < slots.Length; i++)
            buttons.Rows.Add(BindingName(i), profile.Buttons[i]);
    }

    private static int Number(DataGridViewRow row, int index)
    {
        if (!int.TryParse(Convert.ToString(row.Cells[index].Value), out int number))
            throw new InvalidDataException("Preencha os campos numéricos da tabela.");
        return number;
    }

    private Profile ReadEditor()
    {
        axes.EndEdit();
        buttons.EndEdit();
        var candidate = new Profile(
            axes.Rows.Cast<DataGridViewRow>().Select(row =>
                new Axis(Number(row, 1), Number(row, 2), Number(row, 3), Number(row, 4), Number(row, 5),
                    row.Cells[6].Value is true)).ToArray(),
            buttons.Rows.Cast<DataGridViewRow>().Select(row => Number(row, 1)).ToArray());
        if (!candidate.Valid) throw new InvalidDataException("Confira os limites dos eixos e os botões repetidos.");
        return candidate;
    }

    private void Apply(bool save) => Safe(() =>
    {
        var candidate = ReadEditor();
        if (save) candidate.Save(ProfilePath);
        profile = candidate;
        note.Text = "Perfil salvo.";
        Program.Log("Perfil aplicado");
    });

    private void Import() => Safe(() =>
    {
        using var picker = new OpenFileDialog { Filter = "Perfil JSON|*.json" };
        if (picker.ShowDialog(this) != DialogResult.OK) return;
        var candidate = Profile.Load(picker.FileName);
        candidate.Save(ProfilePath);
        profile = candidate;
        Populate();
        note.Text = "Perfil importado.";
    });

    private void Export() => Safe(() =>
    {
        using var picker = new SaveFileDialog { Filter = "Perfil JSON|*.json", FileName = "dragonrise.json" };
        if (picker.ShowDialog(this) == DialogResult.OK) ReadEditor().Save(picker.FileName);
    });

    private void Calibrate()
    {
        if (!input.Connected) throw new InvalidOperationException("Conecte o controle primeiro.");
        if (calibration is not { } range)
        {
            var center = raw.Axes.Select(value => (int)value).ToArray();
            calibration = ((int[])center.Clone(), center, (int[])center.Clone());
            calibrate.Text = "Concluir calibração";
            note.Text = "Gire os dois analógicos até os limites e clique em Concluir calibração.";
            return;
        }

        var candidate = ReadEditor();
        for (int i = 0; i < candidate.Axes.Length; i++)
        {
            var axis = candidate.Axes[i];
            if ((uint)axis.Index >= range.Center.Length) throw new InvalidDataException("Índice de eixo indisponível.");
            int j = axis.Index;
            var calibrated = axis with { Min = range.Min[j], Center = range.Center[j], Max = range.Max[j] };
            if (!calibrated.Valid) throw new InvalidDataException("Mova todos os eixos configurados até os dois extremos.");
            candidate.Axes[i] = calibrated;
        }
        candidate.Save(ProfilePath);
        profile = candidate;
        Populate();
        ResetCalibration();
        note.Text = "Calibração salva.";
    }

    private void ResetCalibration()
    {
        calibration = null;
        calibrate.Text = "Calibrar eixos";
    }

    private void TickInput()
    {
        try
        {
            bool wasConnected = input.Connected;
            raw = input.Poll();
            if (!input.Connected)
            {
                captureRow = -1;
                if (calibration.HasValue) ResetCalibration();
                capturePrompt?.Close();
                if (wasConnected) note.Text = "Controle desconectado. Aguardando reconexão.";
                StopOutput();
            }
            else
            {
                if (calibration is { } range && range.Center.Length == raw.Axes.Length)
                    for (int i = 0; i < raw.Axes.Length; i++)
                    {
                        range.Min[i] = Math.Min(range.Min[i], raw.Axes[i]);
                        range.Max[i] = Math.Max(range.Max[i], raw.Axes[i]);
                    }
                if (captureRow >= 0 && previous.Length == raw.Buttons.Length)
                {
                    int pressed = -1;
                    for (int i = 0; i < raw.Buttons.Length; i++)
                        if (raw.Buttons[i] && !previous[i]) { pressed = i; break; }
                    if (pressed >= 0)
                    {
                        int slot = captureRow;
                        captureRow = -1;
                        capturePrompt?.Close();
                        Safe(() =>
                        {
                            var candidate = profile.Bind(slot, pressed);
                            candidate.Save(ProfilePath);
                            profile = candidate;
                            for (int i = 0; i < candidate.Buttons.Length; i++)
                                buttons.Rows[i].Cells[1].Value = candidate.Buttons[i];
                            note.Text = $"{LayoutSlots[slot]}  ←  Botão {pressed}   •   Perfil salvo";
                        });
                    }
                }
                previous = raw.Buttons;
            }

            var mapped = profile.Map(raw);
            controller.SetConnected(input.Connected);
            mappingPad.SetConnected(input.Connected);
            controller.Display(mapped);
            mappingPad.Display(mapped);
            if (virtualRequested && input.Connected)
            {
                if (output is null)
                {
                    output = new VirtualPad(model);
                    note.Text = $"Saída {model.Name} ativa.";
                }
                output.Send(mapped);
            }

            if (!Visible) return;
            status.Text = input.Description;
            summary.Text = input.Connected ? "●   USB conectado" : "○   USB desconectado";
            summary.ForeColor = input.Connected ? Studio.Green : Studio.Muted;
            outputStatus.Text = output is null ? $"○   {model.Name} inativo" : $"●   {model.Name} ativo";
            outputStatus.ForeColor = output is null ? Studio.Muted : Studio.Green;
            meters.UpdateValues(mapped.LX,mapped.LY,mapped.RX,mapped.RY);
            live.Text = $"Eixos ({raw.Axes.Length})  {string.Join("  ", raw.Axes.Select((a, i) => $"{i}={a,6}"))}\n" +
                $"Botões ({raw.Buttons.Length})  {string.Join(", ", Enumerable.Range(0, raw.Buttons.Length).Where(i => raw.Buttons[i]))}  |  POV ({input.HatCount})  {raw.Hat:X}\n" +
                $"Mapeado  {mapped.LX,6} {mapped.LY,6} {mapped.RX,6} {mapped.RY,6}  |  {mapped.Buttons:X4}  LT {mapped.LT}  RT {mapped.RT}";
        }
        catch (Exception ex)
        {
            if (!virtualRequested) timer.Stop();
            virtualBox.Checked = false;
            Report(new InvalidOperationException($"{model.Name}: {ex.Message}",ex));
        }
    }

    private void ToggleVirtual(object? sender, EventArgs args)
    {
        if (!virtualBox.Checked)
        {
            virtualRequested = false;
            StopOutput();
            return;
        }
        if (MessageBox.Show(this, $"Use apenas a entrada {model.Name} no jogo e desative outras camadas de conversão para evitar comandos duplicados. Ativar a saída virtual?", Text,
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            virtualBox.Checked = false;
            return;
        }
        virtualRequested = true;
    }

    private void StopOutput()
    {
        var active = output;
        output = null;
        if (active is not null) Safe(active.Dispose);
    }

    private void RestoreWindow()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void OpenLogs() => Safe(() =>
    {
        Program.Log("Pasta de dados aberta");
        Process.Start(new ProcessStartInfo(Program.Data) { UseShellExecute = true });
    });

    private void Safe(Action action)
    {
        try { action(); }
        catch (Exception ex) { Report(ex); }
    }

    private void Report(Exception ex)
    {
        note.Text = ex.Message;
        if (Visible) MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        Program.Log(ex.ToString());
    }
}

