using System.Globalization;
using System.IO.Ports;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace ShimHvGeneratorTester;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

public sealed class MainForm : Form
{
    private readonly NumericUpDown _kv = CreateNumeric(40, 150, 1, 80);
    private readonly ComboBox _ma = CreateCombo(new[] { "0025", "0050", "0100", "0125", "0160", "0200", "0250", "0320", "0400", "0500", "0640", "0800", "1000" }, "0100");
    private readonly ComboBox _exposureMs = CreateCombo(new[] { "0001", "0002", "0004", "0008", "0010", "0016", "0020", "0032", "0040", "0050", "0063", "0080", "0100", "0125", "0160", "0200", "0250", "0320", "0400", "0500", "0630", "0800", "1000", "1250", "1600", "2000", "2500", "3200", "4000", "5000", "6300", "8000", "10000" }, "0100");
    private readonly TextBox _mas = CreateReadOnlyText();
    private readonly ComboBox _tubeSelect = CreateCombo(new[] { "0", "1", "2" }, "0");
    private readonly ComboBox _technique = CreateCombo(new[] { "1", "2", "3", "4", "5", "6", "7" }, "2");
    private readonly TextBox _programNumber = CreateText("0000");
    private readonly ComboBox _aecFlag = CreateCombo(new[] { "0", "1" }, "0");
    private readonly ComboBox _filmSensitivity = CreateCombo(new[] { "0", "1", "2" }, "0");
    private readonly ComboBox _density = CreateCombo(new[] { "1", "2", "3", "4", "5", "6", "7" }, "4");
    private readonly ComboBox _aecRegion = CreateCombo(new[] { "1", "2", "3", "4", "8" }, "1");
    private readonly ComboBox _focus = CreateCombo(new[] { "0000", "1000" }, "0000");

    private readonly ComboBox _portName = new() { DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10), FlatStyle = FlatStyle.Flat };
    private readonly Label _serialSettings = new() { Text = "4800, 8, Even, 1, None", AutoSize = true, ForeColor = Color.FromArgb(75, 90, 130) };
    private readonly TextBox _payloadOutput = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, ReadOnly = true, Height = 120, Font = new Font("Consolas", 10.5f) };
    private readonly Label _status = new() { AutoSize = true, ForeColor = Color.FromArgb(20, 110, 60), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };

    public MainForm()
    {
        Text = "HV Generator Tester - B1 Command + RS-232";
        MinimumSize = new Size(980, 720);
        Size = new Size(1120, 800);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(245, 248, 255);

        var title = new Label
        {
            Text = "Тест на високоволтов генератор (рентген)",
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            Dock = DockStyle.Top,
            AutoSize = false,
            Height = 48,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var subtitle = new Label
        {
            Text = "B1 Command (39 байта) + изпращане по RS-232",
            Font = new Font("Segoe UI", 10),
            ForeColor = Color.FromArgb(74, 88, 120),
            Dock = DockStyle.Top,
            AutoSize = false,
            Height = 30,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(8)
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));

        var parametersPanel = CreateCardPanel();
        parametersPanel.Controls.Add(CreateParametersGrid());

        var visualPanel = CreateCardPanel();
        visualPanel.Controls.Add(CreateVisualSummaryPanel());

        content.Controls.Add(parametersPanel, 0, 0);
        content.Controls.Add(visualPanel, 1, 0);

        var root = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 12, 18, 18) };
        root.Controls.Add(content);
        root.Controls.Add(subtitle);
        root.Controls.Add(title);

        Controls.Add(root);

        WireEvents();
        RefreshPorts();
        RecalculateMas();
    }

    private static Panel CreateCardPanel() => new()
    {
        Dock = DockStyle.Fill,
        BackColor = Color.White,
        Padding = new Padding(14),
        Margin = new Padding(8)
    };

    private Control CreateParametersGrid()
    {
        var wrap = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
        wrap.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        wrap.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        wrap.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        wrap.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var header = new Label
        {
            Text = "Входни параметри",
            Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
            Dock = DockStyle.Top,
            Height = 30
        };

        var grid = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 4, RowCount = 7, AutoSize = true };
        for (int i = 0; i < 4; i++)
        {
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        }

        AddField(grid, 0, "kV (40-150)", _kv);
        AddField(grid, 1, "mA", _ma);
        AddField(grid, 2, "Exposure Time (ms)", _exposureMs);
        AddField(grid, 3, "mAs (auto)", _mas);
        AddField(grid, 4, "Tube Select", _tubeSelect);
        AddField(grid, 5, "Technique Select", _technique);
        AddField(grid, 6, "Program Number", _programNumber);
        AddField(grid, 7, "AEC Flag", _aecFlag);
        AddField(grid, 8, "Film Sensitivity", _filmSensitivity);
        AddField(grid, 9, "Density", _density);
        AddField(grid, 10, "AEC Region", _aecRegion);
        AddField(grid, 11, "Focus Select", _focus);

        var buttonRow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, FlowDirection = FlowDirection.LeftToRight };
        var generate = new Button { Text = "Генерирай B1 команда", Width = 230, Height = 36 };
        var reset = new Button { Text = "Нулирай", Width = 120, Height = 36 };
        StyleButton(generate, true);
        StyleButton(reset, false);

        generate.Click += (_, _) => GeneratePayload();
        reset.Click += (_, _) => ResetFields();

        buttonRow.Controls.Add(generate);
        buttonRow.Controls.Add(reset);

        var serialPanel = CreateSerialPanel();

        var outputTitle = new Label
        {
            Text = "B1 Command Output",
            Font = new Font("Segoe UI", 11f, FontStyle.Bold),
            Height = 24,
            Dock = DockStyle.Top
        };

        var outputPanel = new Panel { Dock = DockStyle.Top, Height = 170 };
        _payloadOutput.Dock = DockStyle.Top;
        outputPanel.Controls.Add(_status);
        outputPanel.Controls.Add(_payloadOutput);
        _status.Dock = DockStyle.Bottom;

        wrap.Controls.Add(header, 0, 0);
        wrap.Controls.Add(grid, 0, 1);
        wrap.Controls.Add(buttonRow, 0, 2);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 280 };
        footer.Controls.Add(outputPanel);
        footer.Controls.Add(outputTitle);
        footer.Controls.Add(serialPanel);
        wrap.Controls.Add(footer, 0, 3);

        return wrap;
    }

    private Control CreateSerialPanel()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 4,
            Height = 70,
            Padding = new Padding(0, 6, 0, 8)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));

        var serialTitle = new Label
        {
            Text = "Сериен порт (RS-232):",
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var refreshPorts = new Button { Text = "Обнови COM", Height = 34, Width = 130 };
        StyleButton(refreshPorts, false);
        refreshPorts.Click += (_, _) => RefreshPorts();

        var send = new Button { Text = "Изпрати към генератор", Height = 34, Width = 190 };
        StyleButton(send, true);
        send.Click += (_, _) => SendCurrentPayload();

        var settingsBox = new Panel { Dock = DockStyle.Fill };
        _serialSettings.Dock = DockStyle.Fill;
        settingsBox.Controls.Add(_serialSettings);

        panel.Controls.Add(serialTitle, 0, 0);
        panel.Controls.Add(_portName, 1, 0);
        panel.Controls.Add(refreshPorts, 2, 0);
        panel.Controls.Add(send, 3, 0);

        panel.Controls.Add(settingsBox, 0, 1);
        panel.SetColumnSpan(settingsBox, 4);

        return panel;
    }

    private Control CreateVisualSummaryPanel()
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        panel.Controls.Add(new Label
        {
            Text = "Параметри с картинки",
            Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
            Dock = DockStyle.Top,
            Height = 28
        }, 0, 0);

        var icons = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 8, Padding = new Padding(0, 8, 0, 0) };
        for (int i = 0; i < 8; i++)
        {
            icons.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        icons.Controls.Add(CreateIconRow(SystemIcons.Shield.ToBitmap(), "kV / Tube Voltage"));
        icons.Controls.Add(CreateIconRow(SystemIcons.Information.ToBitmap(), "mA / Tube Current"));
        icons.Controls.Add(CreateIconRow(SystemIcons.Warning.ToBitmap(), "Time / mAs"));
        icons.Controls.Add(CreateIconRow(SystemIcons.Application.ToBitmap(), "Technique / Tube Select"));
        icons.Controls.Add(CreateIconRow(SystemIcons.Question.ToBitmap(), "AEC Flag + Region"));
        icons.Controls.Add(CreateIconRow(SystemIcons.WinLogo.ToBitmap(), "Focus Select (Small/Large)"));
        icons.Controls.Add(CreateIconRow(SystemIcons.Asterisk.ToBitmap(), "Film Sensitivity + Density"));
        icons.Controls.Add(CreateIconRow(SystemIcons.Hand.ToBitmap(), "Program Number / ID Codes"));

        panel.Controls.Add(icons, 0, 1);
        return panel;
    }

    private static Control CreateIconRow(Image icon, string text)
    {
        var row = new Panel { Height = 56, Dock = DockStyle.Top, Padding = new Padding(0, 4, 0, 4) };
        var picture = new PictureBox
        {
            Width = 42,
            Height = 42,
            Image = icon,
            SizeMode = PictureBoxSizeMode.Zoom,
            Dock = DockStyle.Left
        };
        var label = new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10),
            TextAlign = ContentAlignment.MiddleLeft
        };
        row.Controls.Add(label);
        row.Controls.Add(picture);
        return row;
    }

    private void WireEvents()
    {
        _ma.SelectedIndexChanged += (_, _) => RecalculateMas();
        _exposureMs.SelectedIndexChanged += (_, _) => RecalculateMas();
    }

    private void RefreshPorts()
    {
        var previous = _portName.SelectedItem?.ToString();
        _portName.Items.Clear();
        foreach (var name in SerialPort.GetPortNames().OrderBy(name => name))
        {
            _portName.Items.Add(name);
        }

        if (_portName.Items.Count == 0)
        {
            _portName.Items.Add("(няма COM порт)");
            _portName.SelectedIndex = 0;
            _portName.Enabled = false;
            return;
        }

        _portName.Enabled = true;
        _portName.SelectedItem = previous is not null && _portName.Items.Contains(previous)
            ? previous
            : _portName.Items[0];
    }

    private void RecalculateMas()
    {
        var ma = int.Parse(_ma.Text, CultureInfo.InvariantCulture);
        var ms = int.Parse(_exposureMs.Text, CultureInfo.InvariantCulture);
        var mas = ma * ms / 1000.0;
        _mas.Text = mas.ToString("0.###", CultureInfo.InvariantCulture);
    }

    private void ResetFields()
    {
        _kv.Value = 80;
        _ma.SelectedItem = "0100";
        _exposureMs.SelectedItem = "0100";
        _tubeSelect.SelectedItem = "0";
        _technique.SelectedItem = "2";
        _programNumber.Text = "0000";
        _aecFlag.SelectedItem = "0";
        _filmSensitivity.SelectedItem = "0";
        _density.SelectedItem = "4";
        _aecRegion.SelectedItem = "1";
        _focus.SelectedItem = "0000";
        RecalculateMas();
        _payloadOutput.Clear();
        _status.Text = string.Empty;
    }

    private string? BuildPayloadOrShowError()
    {
        if (!Regex.IsMatch(_programNumber.Text, "^\\d{0,4}$"))
        {
            SetError("Program Number трябва да е до 4 цифри.");
            return null;
        }

        var payload = string.Concat(
            "01",
            "0",
            _tubeSelect.Text,
            _technique.Text,
            "00000000",
            ((int)_kv.Value).ToString("0000", CultureInfo.InvariantCulture),
            _ma.Text.PadLeft(4, '0'),
            _exposureMs.Text.PadLeft(4, '0'),
            _programNumber.Text.PadLeft(4, '0'),
            _aecFlag.Text,
            _filmSensitivity.Text,
            _density.Text,
            _aecRegion.Text,
            "00",
            _focus.Text);

        var bytes = Encoding.ASCII.GetBytes(payload);
        _payloadOutput.Text = $"ASCII Payload:\r\n{payload}\r\n\r\nByte Length: {bytes.Length}\r\nHex:\r\n{BitConverter.ToString(bytes).Replace('-', ' ')}";

        if (bytes.Length != 39)
        {
            SetError($"ГРЕШКА: Дължината е {bytes.Length} байта (очаквани 39).");
            return null;
        }

        SetOk("OK: Командата е валидна 39-байтова ASCII структура.");
        return payload;
    }

    private void GeneratePayload() => BuildPayloadOrShowError();

    private void SendCurrentPayload()
    {
        var payload = BuildPayloadOrShowError();
        if (payload is null)
        {
            return;
        }

        if (!_portName.Enabled || _portName.SelectedItem is null)
        {
            SetError("Няма наличен COM порт.");
            return;
        }

        var portName = _portName.SelectedItem.ToString();
        if (string.IsNullOrWhiteSpace(portName) || portName.Contains("няма COM", StringComparison.OrdinalIgnoreCase))
        {
            SetError("Избери валиден COM порт.");
            return;
        }

        try
        {
            using var serial = new SerialPort(portName, 4800, Parity.Even, 8, StopBits.One)
            {
                Handshake = Handshake.None,
                Encoding = Encoding.ASCII,
                ReadTimeout = 1000,
                WriteTimeout = 1000
            };

            serial.Open();
            serial.Write(payload);

            SetOk($"Изпратено успешно към {portName} с настройки 4800,8,E,1,None.");
        }
        catch (Exception ex)
        {
            SetError($"Грешка при изпращане към {portName}: {ex.Message}");
        }
    }

    private void SetError(string message)
    {
        _status.ForeColor = Color.Maroon;
        _status.Text = message;
    }

    private void SetOk(string message)
    {
        _status.ForeColor = Color.FromArgb(20, 110, 60);
        _status.Text = message;
    }

    private static void AddField(TableLayoutPanel grid, int index, string labelText, Control control)
    {
        int row = index / 4;
        int col = index % 4;

        while (grid.RowCount <= row)
        {
            grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            grid.RowCount++;
        }

        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8), Height = 78 };
        var label = new Label { Text = labelText, Dock = DockStyle.Top, Height = 22, Font = new Font("Segoe UI", 9.3f) };
        control.Dock = DockStyle.Top;
        control.Height = 32;
        panel.Controls.Add(control);
        panel.Controls.Add(label);
        grid.Controls.Add(panel, col, row);
    }

    private static NumericUpDown CreateNumeric(int min, int max, int step, int value) => new()
    {
        Minimum = min,
        Maximum = max,
        Increment = step,
        Value = value,
        Font = new Font("Segoe UI", 10),
        BorderStyle = BorderStyle.FixedSingle
    };

    private static ComboBox CreateCombo(IEnumerable<string> values, string selected)
    {
        var combo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 10),
            FlatStyle = FlatStyle.Flat
        };

        foreach (var value in values)
        {
            combo.Items.Add(value);
        }

        combo.SelectedItem = selected;
        return combo;
    }

    private static TextBox CreateReadOnlyText() => new()
    {
        ReadOnly = true,
        Font = new Font("Segoe UI", 10),
        BackColor = Color.FromArgb(240, 244, 255)
    };

    private static TextBox CreateText(string text) => new()
    {
        Text = text,
        Font = new Font("Segoe UI", 10)
    };

    private static void StyleButton(Button button, bool primary)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        if (primary)
        {
            button.BackColor = Color.FromArgb(39, 105, 230);
            button.ForeColor = Color.White;
        }
        else
        {
            button.BackColor = Color.FromArgb(231, 237, 252);
            button.ForeColor = Color.FromArgb(28, 48, 102);
        }

        UpdateRoundRegion(button);
        button.Resize += (_, _) => UpdateRoundRegion(button);
    }

    private static void UpdateRoundRegion(Button button)
    {
        var hRgn = CreateRoundRectRgn(0, 0, button.Width, button.Height, 12, 12);
        button.Region = Region.FromHrgn(hRgn);
        DeleteObject(hRgn);
    }

    [DllImport("gdi32.dll", EntryPoint = "CreateRoundRectRgn")]
    private static extern IntPtr CreateRoundRectRgn(int left, int top, int right, int bottom, int width, int height);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);
}
