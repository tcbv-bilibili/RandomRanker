using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Windows.Devices.Enumeration;
using Windows.Graphics.Imaging;
using Windows.Media.Capture;
using Windows.Media.MediaProperties;
using Windows.Storage.Streams;
using SD = System.Drawing;
using SDI = System.Drawing.Imaging;
using Panel = System.Windows.Forms.Panel;

namespace RandomRanker;

/// <summary>摄像头拍照窗口：实时预览 → 拍照 → 返回临时 PNG 路径供 OCR 识别。</summary>
public sealed class CameraForm : Form
{
    private readonly Palette _p;

    private Panel _content = null!, _titleBar = null!;
    private Label _tbIcon = null!, _tbTitle = null!;
    private CaptionButton _btnClose = null!;
    private PictureBox _preview = null!;
    private Label _lblStatus = null!;
    private FlatButton _btnCapture = null!, _btnSwitch = null!, _btnCancel = null!;

    private IReadOnlyList<DeviceInformation> _devices = Array.Empty<DeviceInformation>();
    private int _deviceIndex;
    private MediaCapture? _capture;
    private CancellationTokenSource? _loopCts;
    private Bitmap? _lastFrame;
    private bool _capturing, _switching, _closing;

    /// <summary>拍照得到的临时 PNG 文件路径（由调用方识别完成后删除）。</summary>
    public string? CapturedPath { get; private set; }

    public CameraForm(Palette palette, bool autoStart = true)
    {
        _p = palette;
        BuildUi();
        ApplyTheme();
        if (autoStart) Shown += async (_, _) => await StartCameraAsync();
    }

    private void BuildUi()
    {
        SuspendLayout();

        Text = L.T("CamTitle");
        Font = new Font("Microsoft YaHei UI", 9.5f);
        FormBorderStyle = FormBorderStyle.None;
        Padding = new Padding(1);
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(860, 620);
        DoubleBuffered = true;
        AutoScaleMode = AutoScaleMode.Dpi;

        try { Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!); } catch { }

        // Win11 风格自绘标题栏
        _titleBar = new Panel { Location = new Point(1, 1), Size = new Size(860 - 1 - 46, 36) };
        _tbIcon = new Label
        {
            Text = "🏆",
            Font = new Font("Segoe UI Emoji", 10.5f),
            AutoSize = true,
            Location = new Point(12, 7),
            BackColor = Color.Transparent
        };
        _tbTitle = new Label
        {
            Text = L.T("CamTitle"),
            Font = new Font("Microsoft YaHei UI", 10f),
            AutoSize = true,
            Location = new Point(40, 8),
            BackColor = Color.Transparent
        };
        _titleBar.Controls.Add(_tbIcon);
        _titleBar.Controls.Add(_tbTitle);
        _btnClose = new CaptionButton(CaptionButton.Glyph.Close) { Location = new Point(860 - 1 - 46, 1), Size = new Size(46, 32) };
        _btnClose.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        foreach (var dragArea in new Control[] { _titleBar, _tbIcon, _tbTitle })
        {
            dragArea.MouseDown += (_, e) =>
            {
                if (e.Button == MouseButtons.Left) WindowFx.BeginDrag(this);
            };
        }

        _content = new Panel { Location = new Point(1, 37), Size = new Size(858, 582) };

        _preview = new PictureBox
        {
            Location = new Point(24, 24),
            Size = new Size(810, 440),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.FromArgb(10, 12, 16),
            TabStop = false
        };

        _lblStatus = new Label
        {
            Text = "",
            Font = new Font("Microsoft YaHei UI", 9f),
            AutoSize = false,
            Location = new Point(24, 474),
            Size = new Size(810, 24),
            BackColor = Color.Transparent
        };

        _btnCapture = new FlatButton(L.T("CamCapture")) { Location = new Point(624, 510), Size = new Size(210, 46) };
        _btnCapture.Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold);
        _btnCapture.Click += async (_, _) => await CaptureAsync();

        _btnSwitch = new FlatButton(L.T("CamSwitch")) { Location = new Point(464, 510), Size = new Size(146, 46) };
        _btnSwitch.Font = new Font("Microsoft YaHei UI", 9.5f);
        _btnSwitch.Enabled = false;
        _btnSwitch.Click += async (_, _) => await SwitchCameraAsync();

        _btnCancel = new FlatButton(L.T("CamCancel")) { Location = new Point(344, 510), Size = new Size(108, 46) };
        _btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        _content.Controls.AddRange(new Control[] { _preview, _lblStatus, _btnCancel, _btnSwitch, _btnCapture });
        Controls.AddRange(new Control[] { _content, _titleBar, _btnClose });
        _btnClose.BringToFront();

        CancelButton = _btnCancel;
        ResumeLayout(true);
    }

    private void ApplyTheme()
    {
        var p = _p;
        BackColor = p.Bg;
        ForeColor = p.Text;
        _content.BackColor = p.Bg;
        _titleBar.BackColor = p.Bg;
        _tbIcon.ForeColor = p.Accent;
        _tbTitle.ForeColor = p.Text;
        var capHover = p.IsDark ? Color.FromArgb(42, 49, 59) : Color.FromArgb(230, 233, 238);
        var capPressed = p.IsDark ? Color.FromArgb(56, 63, 74) : Color.FromArgb(214, 219, 226);
        _btnClose.SetTheme(p.Text, capHover, capPressed);
        _lblStatus.ForeColor = p.Muted;
        _preview.BackColor = p.IsDark ? Color.FromArgb(10, 12, 16) : Color.FromArgb(24, 28, 34);
        _btnCancel.SetColors(p.Card, p.Text, p.GhostHover, p.Border);
        _btnSwitch.SetColors(p.Card, p.Text, p.GhostHover, p.Border);
        _btnCapture.SetColors(p.Accent, Color.White, p.AccentHover);
        WindowFx.Apply(this, p.IsDark, 10);
        Invalidate(true);
    }

    // ───────────────────────── 摄像头 ─────────────────────────

    private async Task StartCameraAsync()
    {
        _lblStatus.Text = L.T("CamStarting");
        try
        {
            var infos = await DeviceInformation.FindAllAsync(DeviceClass.VideoCapture);
            _devices = infos.Where(d => d.IsEnabled).ToList();
        }
        catch (Exception ex)
        {
            FailAndClose(ex);
            return;
        }

        if (_devices.Count == 0)
        {
            MessageBox.Show(this, L.T("CamNoDevice"), L.T("CamTitle"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.Cancel;
            Close();
            return;
        }

        _btnSwitch.Enabled = _devices.Count > 1;
        _btnSwitch.Visible = _devices.Count > 1;
        await StartDeviceAsync();
    }

    private async Task StartDeviceAsync()
    {
        await StopPreviewAsync();
        if (_closing) return;

        var dev = _devices[_deviceIndex];
        var capture = new MediaCapture();
        try
        {
            var settings = new MediaCaptureInitializationSettings
            {
                VideoDeviceId = dev.Id,
                StreamingCaptureMode = StreamingCaptureMode.Video,
                MemoryPreference = MediaCaptureMemoryPreference.Cpu,
                SharingMode = MediaCaptureSharingMode.ExclusiveControl
            };
            await capture.InitializeAsync(settings);
            await capture.StartPreviewAsync();
        }
        catch (Exception ex)
        {
            try { capture.Dispose(); } catch { }
            FailAndClose(ex);
            return;
        }

        _capture = capture;
        _loopCts = new CancellationTokenSource();
        _lblStatus.Text = L.F("CamReadyFmt", dev.Name);
        _ = PreviewLoopAsync(capture, _loopCts.Token);
    }

    private async Task PreviewLoopAsync(MediaCapture capture, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested && !_closing)
        {
            try
            {
                using var frame = await capture.GetPreviewFrameAsync();
                if (ct.IsCancellationRequested || _closing) break;
                var sb = frame.SoftwareBitmap;
                if (sb == null) continue;
                using var bmp = SoftwareBitmapToBitmap(sb);
                if (bmp == null) continue;

                void UpdatePreview()
                {
                    if (_closing || IsDisposed) return;
                    var next = new SD.Bitmap(bmp);
                    var old = _preview.Image;
                    _preview.Image = next;
                    try { old?.Dispose(); } catch { }
                    _lastFrame?.Dispose();
                    _lastFrame = new SD.Bitmap(bmp);
                }

                if (InvokeRequired) BeginInvoke((Action)UpdatePreview);
                else UpdatePreview();
            }
            catch (OperationCanceledException) { break; }
            catch (Exception)
            {
                if (ct.IsCancellationRequested || _closing) break;
                await Task.Delay(120);
            }
        }
    }

    private async Task CaptureAsync()
    {
        if (_capture == null || _capturing || _switching || _closing) return;
        _capturing = true;
        _btnCapture.Enabled = false;
        _btnSwitch.Enabled = false;
        _btnCancel.Enabled = false;
        _lblStatus.Text = L.T("CamCapturing");

        SD.Bitmap? photo = null;
        try
        {
            // 优先抓取全分辨率静态照片
            try
            {
                using var ras = new InMemoryRandomAccessStream();
                await _capture.CapturePhotoToStreamAsync(ImageEncodingProperties.CreateJpeg(), ras);
                if (ras.Size > 0)
                {
                    var bytes = new byte[ras.Size];
                    using (var reader = new DataReader(ras.GetInputStreamAt(0)))
                    {
                        await reader.LoadAsync((uint)ras.Size);
                        reader.ReadBytes(bytes);
                    }
                    using var ms = new MemoryStream(bytes);
                    using var decoded = new SD.Bitmap(ms);
                    photo = new SD.Bitmap(decoded);
                }
            }
            catch { /* 部分摄像头不支持静态拍照，回退到预览帧 */ }

            if (photo == null && _lastFrame != null)
                photo = new SD.Bitmap(_lastFrame);

            if (photo == null)
            {
                _lblStatus.Text = L.T("CamNoFrame");
                return;
            }

            var path = Path.Combine(Path.GetTempPath(), "rr_cam_" + Guid.NewGuid().ToString("N") + ".png");
            photo.Save(path, SDI.ImageFormat.Png);
            CapturedPath = path;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            _lblStatus.Text = L.F("CamInitFailFmt", ex.Message);
        }
        finally
        {
            photo?.Dispose();
            _capturing = false;
            if (!IsDisposed && !_closing)
            {
                _btnCapture.Enabled = true;
                _btnSwitch.Enabled = _devices.Count > 1;
                _btnCancel.Enabled = true;
            }
        }
    }

    private async Task SwitchCameraAsync()
    {
        if (_switching || _capturing || _closing || _devices.Count <= 1) return;
        _switching = true;
        _btnCapture.Enabled = false;
        _btnSwitch.Enabled = false;
        _btnCancel.Enabled = false;
        try
        {
            _deviceIndex = (_deviceIndex + 1) % _devices.Count;
            _lblStatus.Text = L.T("CamStarting");
            var oldLoop = _loopCts; _loopCts = null;
            try { oldLoop?.Cancel(); } catch { }
            // 旧设备释放后需要拿到新设备
            await StopPreviewAsync();
            _devices = await RefreshDevicesAsync();
            if (_devices.Count > 1) _deviceIndex %= _devices.Count;
            await StartDeviceAsync();
        }
        catch (Exception ex)
        {
            FailAndClose(ex);
        }
        finally
        {
            _switching = false;
            if (!IsDisposed && !_closing)
            {
                _btnCapture.Enabled = _capture != null;
                _btnSwitch.Enabled = _devices.Count > 1;
                _btnCancel.Enabled = true;
            }
        }
    }

    private static async Task<IReadOnlyList<DeviceInformation>> RefreshDevicesAsync()
    {
        try
        {
            var infos = await DeviceInformation.FindAllAsync(DeviceClass.VideoCapture);
            return infos.Where(d => d.IsEnabled).ToList();
        }
        catch { return Array.Empty<DeviceInformation>(); }
    }

    private async Task StopPreviewAsync()
    {
        var cts = _loopCts;
        _loopCts = null;
        try { cts?.Cancel(); } catch { }
        try { cts?.Dispose(); } catch { }

        var cap = _capture;
        _capture = null;
        if (cap != null)
        {
            try { await cap.StopPreviewAsync(); } catch { }
            try { cap.Dispose(); } catch { }
        }
    }

    private void FailAndClose(Exception ex)
    {
        if (_closing) return;
        var msg = ex is UnauthorizedAccessException
            ? L.T("CamNoPermission")
            : L.F("CamInitFailFmt", ex.Message);
        MessageBox.Show(this, msg, L.T("CamTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        DialogResult = DialogResult.Cancel;
        Close();
    }

    // ───────────────────────── 位图转换 ─────────────────────────

    private static SD.Bitmap? SoftwareBitmapToBitmap(SoftwareBitmap sb)
    {
        SoftwareBitmap? converted = null;
        try
        {
            var src = sb;
            if (src.BitmapPixelFormat != BitmapPixelFormat.Bgra8 || src.BitmapAlphaMode != BitmapAlphaMode.Premultiplied)
            {
                converted = SoftwareBitmap.Convert(src, BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);
                src = converted;
            }

            int w = src.PixelWidth, h = src.PixelHeight;
            if (w <= 0 || h <= 0) return null;

            var bytes = new byte[w * h * 4];
            var buffer = new Windows.Storage.Streams.Buffer((uint)bytes.Length) { Length = (uint)bytes.Length };
            src.CopyToBuffer(buffer);
            using (var reader = DataReader.FromBuffer(buffer))
                reader.ReadBytes(bytes);

            var bmp = new SD.Bitmap(w, h, SDI.PixelFormat.Format32bppArgb);
            var data = bmp.LockBits(new SD.Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, SDI.PixelFormat.Format32bppArgb);
            try
            {
                int stride = data.Stride;
                if (stride == w * 4)
                {
                    Marshal.Copy(bytes, 0, data.Scan0, bytes.Length);
                }
                else
                {
                    for (int y = 0; y < h; y++)
                    {
                        var row = new byte[w * 4];
                        System.Buffer.BlockCopy(bytes, y * w * 4, row, 0, row.Length);
                        Marshal.Copy(row, 0, data.Scan0 + y * stride, row.Length);
                    }
                }
            }
            finally { bmp.UnlockBits(data); }
            return bmp;
        }
        catch
        {
            return null;
        }
        finally
        {
            try { converted?.Dispose(); } catch { }
        }
    }

    // ───────────────────────── 窗口行为 ─────────────────────────

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        WindowFx.EnableBorderless(this, false);
        WindowFx.Apply(this, _p.IsDark, 10);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        WindowFx.Clip(this, 10);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        WindowFx.PaintRoundedBorder(e.Graphics, ClientSize, _p.Border, 10);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _closing = true;
        var cts = _loopCts;
        _loopCts = null;
        try { cts?.Cancel(); } catch { }
        base.OnFormClosing(e);
    }

    protected override async void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);
        await StopPreviewAsync();
        try
        {
            _preview.Image?.Dispose();
            _preview.Image = null;
            _lastFrame?.Dispose();
            _lastFrame = null;
        }
        catch { }
    }
}