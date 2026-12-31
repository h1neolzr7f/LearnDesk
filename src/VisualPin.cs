using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Threading.Tasks;
using static Study.UI;
using static Study.Engine;
using RectD = System.Drawing.Rectangle;
namespace Study
{
    internal partial class Companion
    {
        Shot previewPin;
        RectD spotRect;
        DateTime expires;
        void DropPreview()
        {
            previewPin?.Dispose();
            previewPin = null;
            spotRect = RectD.Empty;
        }
        static internal RectD Pixel(RectD area, double x, double y, double w, double h)
        {
            if (!(w > 0 && h > 0 && x >= 0 && y >= 0 && x < w && y < h) || area.Width < 3 || area.Height < 3)
                return RectD.Empty;
            var rect = new RectD(area.X + (int)(area.Width * x / w) - 20, area.Y + (int)(area.Height * y / h) - 15, 40, 30);
            return RectD.Intersect(area, rect);
        }
        bool DrawPreview(IntPtr fg)
        {
            if (previewPin == null || spotRect.IsEmpty)
                return false;
            try
            {
                if (DateTime.UtcNow < expires && fg == previewPin.H && previewPin.Current && Box(fg) == previewPin.Original && OnTop(fg, spotRect) && previewPin.Similar(spotRect, true))
                {
                    Mark(spotRect);
                    Status(office != null ? "临时标注 · 完成后按 Ctrl+S。" : "临时标注 · 请核对位置，完成后手动确认。");
                    return true;
                }
            }
            catch { }
            HideFrame();
            DropPreview();
            Status("画面变化或标注已过期，可以重新校准。");
            return true;
        }
        async void PickPicture()
        {
            if (ended || busy || !paused || !trip.IsAi || !trip.screen.Current)
                return;
            var h = trip.screen.H;
            if (MessageBox.Show(this, "将短暂隐藏教练，截取所选窗口区域，包括其他窗口遮挡的内容。仅在本机预览和识字，图片不会发送或写入学习记录。请先隐藏隐私信息。", "本机截图找位置", MessageBoxButton.OKCancel, MessageBoxImage.Question, MessageBoxResult.Cancel) != MessageBoxResult.OK)
                return;
            busy = true;
            DropPreview();
            try
            {
                Opacity = 0;
                FocusTarget(h);
                await Task.Delay(480);
                if (ended)
                    return;
                var r = Box(h);
                var area = RectD.Intersect(r, System.Windows.Forms.SystemInformation.VirtualScreen);
                if (!trip.screen.Current || GetForegroundWindow() != h || area.Width < 40 || area.Height < 30)
                    throw new Exception();
                previewPin = new Shot { H = h, ProcessId = trip.screen.ProcessId, Area = area, Original = r, Image = Shot.Grab(area) };
                if (!previewPin.Current || GetForegroundWindow() != h || Box(h) != r)
                    throw new Exception();
                Opacity = 1;
                var captured = previewPin;
                var image = new Image { Source = Picture(Shot.Encode(captured.Image, 2200)), Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Width = 660 };
                var viewer = new ScrollViewer { Content = image, MaxHeight = Math.Max(140, MaxHeight * .40), HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
                void Select(RectD pos)
                {
                    if (ended || captured != previewPin || pos.Width < 4 || pos.Height < 4)
                        return;
                    trip.pin = null;
                    trip.Suspend();
                    scanning = null;
                    paused = false;
                    samples = null;
                    spotRect = pos;
                    expires = DateTime.UtcNow.AddSeconds(8);
                    Render();
                    if (trip.screen.Current)
                        FocusTarget(h);
                }
                image.MouseLeftButtonUp += (o, e) => { var p = e.GetPosition(image); Select(Pixel(area, p.X, p.Y, image.ActualWidth, image.ActualHeight)); };
                var results = Stack();
                var search = Input();
                var words = new List<Item>();
                var info = T("正在本机识别文字…", 12, muted);
                void ShowWords()
                {
                    results.Children.Clear();
                    foreach (var item in Lookup.Order(words, search.Text).Take(12))
                    {
                        results.Children.Add(B(Cut(item.name, 18) + "   ·   " + (item.box.Left - area.Left) + "," + (item.box.Top - area.Top), () => Select(item.box)));
                    }
                }
                search.TextChanged += (o, e) => ShowWords();
                Content = Scroll(Panel(Stack(T("点图上的目标，临时标出 8 秒", 16, ink, true, 5), T("可拖动滚动条，或在下方搜索识别到的文字。", 13, muted, false, 8),
                 Row(B("返回带练", () => { DropPreview(); paused = false; UpdateStep(); if (trip.screen.Current) FocusTarget(h); }), B("缩小", () => image.Width = Math.Max(296, image.Width / 1.5)), B("放大", () => image.Width = Math.Min(2200, image.Width * 1.5))),
                 viewer, Gap(search, 0, 9), info, results), white, 12));
                busy = false;
                using (var copy = (System.Drawing.Bitmap)captured.Image.Clone())
                {
                    try
                    {
                        var ocr = await Task.Run(() => Shot.Text(copy, area));
                        if (ended || previewPin != captured || !paused)
                            return;
                        words = ocr.Take(500).ToList();
                        info.Text = "可搜索 " + words.Count + " 个文字候选";
                        ShowWords();
                    }
                    catch { info.Text = "识字不可用，可以直接点图。"; }
                }
            }
            catch { if (!ended) { DropPreview(); paused = false; UpdateStep(); Status("无法核对原窗口，已取消截图。", true); } }
            finally { busy = false; if (!ended) Opacity = 1; }
        }
    }
}
