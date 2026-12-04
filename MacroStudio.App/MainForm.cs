using System.Text.Json;

namespace MacroStudio.App;

public sealed class MainForm : Form
{
    private readonly Button _record = new() { Text = "● Record", Width = 110, Height = 36 };
    private readonly Button _stop = new() { Text = "■ Stop", Width = 90, Height = 36, Enabled = false };
    private readonly Button _play = new() { Text = "▶ Play", Width = 90, Height = 36 };
    private readonly Button _save = new() { Text = "Save", Width = 90, Height = 36 };
    private readonly Button _load = new() { Text = "Load", Width = 90, Height = 36 };
    private readonly Label _status = new() { AutoSize = true, Text = "Idle" };
    private readonly Label _backend = new() { AutoSize = true, Text = "Backend: Windows SendInput (user mode)" };
    private readonly ListView _events = new() { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true };
    private readonly List<MacroEvent> _macro = new();
    private readonly SendInputBackend _input = new();
    private GlobalInputHook? _hook;
    private CancellationTokenSource? _playCts;
    private bool _recording;

    public MainForm()
    {
        Text = "Macro Studio";
        Width = 900; Height = 600; MinimumSize = new Size(700, 420);
        StartPosition = FormStartPosition.CenterScreen;
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 54, Padding = new Padding(10), WrapContents = false };
        top.Controls.AddRange(new Control[] { _record, _stop, _play, _save, _load, _status });
        _status.Padding = new Padding(12, 10, 0, 0);
        _events.Columns.Add("Time (ms)", 100); _events.Columns.Add("Action", 160);
        _events.Columns.Add("X", 100); _events.Columns.Add("Y", 100); _events.Columns.Add("Data / VK", 140);
        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 34, Padding = new Padding(10, 7, 10, 0) };
        bottom.Controls.Add(_backend);
        Controls.Add(_events); Controls.Add(bottom); Controls.Add(top);

        _record.Click += (_, _) => StartRecording();
        _stop.Click += (_, _) => StopAll();
        _play.Click += async (_, _) => await PlayAsync();
        _save.Click += (_, _) => SaveMacro();
        _load.Click += (_, _) => LoadMacro();
        FormClosing += (_, _) => StopAll();
    }

    private void StartRecording()
    {
        StopAll();
        _macro.Clear(); _events.Items.Clear();
        _hook = new GlobalInputHook();
        _hook.Input += e => { if (_recording) BeginInvoke(new Action(() => AddEvent(e))); };
        try
        {
            _hook.Start(); _recording = true;
            _status.Text = "Recording…"; _record.Enabled = false; _stop.Enabled = true; _play.Enabled = false;
        }
        catch (Exception ex) { _hook.Dispose(); _hook = null; MessageBox.Show(this, ex.Message, "Recording error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private void AddEvent(MacroEvent e)
    {
        _macro.Add(e);
        var item = new ListViewItem(e.AtMs.ToString());
        item.SubItems.Add(e.Type.ToString()); item.SubItems.Add(e.X.ToString());
        item.SubItems.Add(e.Y.ToString()); item.SubItems.Add(e.Data.ToString());
        _events.Items.Add(item);
        if (_events.Items.Count > 0) _events.EnsureVisible(_events.Items.Count - 1);
        _status.Text = $"Recording… {_macro.Count} events";
    }

    private void StopAll()
    {
        _recording = false;
        _hook?.Dispose(); _hook = null;
        _playCts?.Cancel(); _playCts?.Dispose(); _playCts = null;
        _record.Enabled = true; _stop.Enabled = false; _play.Enabled = true;
        _status.Text = "Idle";
    }

    private async Task PlayAsync()
    {
        if (_macro.Count == 0) { MessageBox.Show(this, "Record or load a macro first."); return; }
        StopAll();
        _playCts = new CancellationTokenSource();
        var token = _playCts.Token;
        _record.Enabled = false; _play.Enabled = false; _stop.Enabled = true;
        _status.Text = "Playing…";
        try
        {
            long previous = 0;
            foreach (var e in _macro)
            {
                token.ThrowIfCancellationRequested();
                int delay = (int)Math.Clamp(e.AtMs - previous, 0, 60000);
                if (delay > 0) await Task.Delay(delay, token);
                _input.Send(e);
                previous = e.AtMs;
            }
            _status.Text = "Playback complete";
        }
        catch (OperationCanceledException) { _status.Text = "Playback stopped"; }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Playback error", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        finally
        {
            _playCts?.Dispose(); _playCts = null;
            _record.Enabled = true; _play.Enabled = true; _stop.Enabled = false;
        }
    }

    private void SaveMacro()
    {
        using var dlg = new SaveFileDialog { Filter = "Macro JSON (*.json)|*.json", FileName = "macro.json" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        File.WriteAllText(dlg.FileName, JsonSerializer.Serialize(new MacroDocument { Events = _macro.ToList() }, new JsonSerializerOptions { WriteIndented = true }));
        _status.Text = $"Saved {_macro.Count} events";
    }

    private void LoadMacro()
    {
        using var dlg = new OpenFileDialog { Filter = "Macro JSON (*.json)|*.json" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var doc = JsonSerializer.Deserialize<MacroDocument>(File.ReadAllText(dlg.FileName));
            if (doc?.Version != 1 || doc.Events.Count > 100000) throw new InvalidDataException("Unsupported or oversized macro file.");
            _macro.Clear(); _macro.AddRange(doc.Events.OrderBy(e => e.AtMs));
            _events.Items.Clear(); foreach (var e in _macro) AddEvent(e);
            _status.Text = $"Loaded {_macro.Count} events";
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Load error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}
