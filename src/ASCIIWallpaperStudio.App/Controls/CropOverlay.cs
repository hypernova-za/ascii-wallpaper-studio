using ASCIIWallpaperStudio.Core.Models;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace ASCIIWallpaperStudio.App.Controls;

/// <summary>Interactive crop-rectangle overlay for Manual crop mode. Drawn over the Source Image preview
/// (shares the same Grid cell so Bounds match the Image control's arranged size exactly, no manual size-sync
/// needed); coordinates are translated between control space, the Uniform-stretch letterboxed image space, and
/// the NormalizedRect's 0..1 space relative to the source bitmap's own pixel dimensions.</summary>
public sealed class CropOverlay : Control
{
    private const double HandleSize = 8;
    private const double HandleHitTolerance = 10;
    private const double MinNormalizedExtent = 0.02;

    public static readonly StyledProperty<Bitmap?> SourceBitmapProperty =
        AvaloniaProperty.Register<CropOverlay, Bitmap?>(nameof(SourceBitmap));

    public static readonly StyledProperty<double> TargetAspectRatioProperty =
        AvaloniaProperty.Register<CropOverlay, double>(nameof(TargetAspectRatio), 16.0 / 9.0);

    public static readonly StyledProperty<NormalizedRect> NormalizedRectProperty =
        AvaloniaProperty.Register<CropOverlay, NormalizedRect>(
            nameof(NormalizedRect), NormalizedRect.FullFrame, defaultBindingMode: BindingMode.TwoWay);

    private enum DragMode { None, Move, TopLeft, TopRight, BottomLeft, BottomRight }

    private DragMode _dragMode = DragMode.None;
    private Point _dragStartPointerControlSpace;
    private NormalizedRect _dragStartRect;
    private (double X, double Y) _resizeAnchor;

    static CropOverlay()
    {
        AffectsRender<CropOverlay>(SourceBitmapProperty, TargetAspectRatioProperty, NormalizedRectProperty, BoundsProperty);
    }

    public Bitmap? SourceBitmap
    {
        get => GetValue(SourceBitmapProperty);
        set => SetValue(SourceBitmapProperty, value);
    }

    public double TargetAspectRatio
    {
        get => GetValue(TargetAspectRatioProperty);
        set => SetValue(TargetAspectRatioProperty, value);
    }

    public NormalizedRect NormalizedRect
    {
        get => GetValue(NormalizedRectProperty);
        set => SetValue(NormalizedRectProperty, value);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (SourceBitmap is null)
        {
            return;
        }

        var point = e.GetPosition(this);
        var rectControlSpace = ToControlSpace(NormalizedRect);

        _dragMode = HitTestHandle(point, rectControlSpace);
        if (_dragMode == DragMode.None && rectControlSpace.Contains(point))
        {
            _dragMode = DragMode.Move;
        }

        if (_dragMode == DragMode.None)
        {
            return;
        }

        _dragStartPointerControlSpace = point;
        _dragStartRect = NormalizedRect;
        if (_dragMode is DragMode.TopLeft or DragMode.TopRight or DragMode.BottomLeft or DragMode.BottomRight)
        {
            _resizeAnchor = _dragMode switch
            {
                DragMode.TopLeft => (_dragStartRect.X + _dragStartRect.Width, _dragStartRect.Y + _dragStartRect.Height),
                DragMode.TopRight => (_dragStartRect.X, _dragStartRect.Y + _dragStartRect.Height),
                DragMode.BottomLeft => (_dragStartRect.X + _dragStartRect.Width, _dragStartRect.Y),
                DragMode.BottomRight => (_dragStartRect.X, _dragStartRect.Y),
                _ => (0, 0),
            };
        }

        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_dragMode == DragMode.None || SourceBitmap is null)
        {
            return;
        }

        var point = e.GetPosition(this);
        var (normX, normY) = ToNormalized(point);

        NormalizedRect = _dragMode == DragMode.Move
            ? ApplyMove(normX, normY)
            : ApplyResize(normX, normY);

        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_dragMode == DragMode.None)
        {
            return;
        }

        e.Pointer.Capture(null);
        _dragMode = DragMode.None;
        e.Handled = true;
    }

    private NormalizedRect ApplyMove(double pointerNormX, double pointerNormY)
    {
        var (startPointerNormX, startPointerNormY) = ToNormalized(_dragStartPointerControlSpace);
        var dx = pointerNormX - startPointerNormX;
        var dy = pointerNormY - startPointerNormY;

        var x = Math.Clamp(_dragStartRect.X + dx, 0, 1 - _dragStartRect.Width);
        var y = Math.Clamp(_dragStartRect.Y + dy, 0, 1 - _dragStartRect.Height);
        return new NormalizedRect(x, y, _dragStartRect.Width, _dragStartRect.Height);
    }

    private NormalizedRect ApplyResize(double pointerNormX, double pointerNormY)
    {
        // NormalizedRect is normalized against the source bitmap's own (usually non-square) pixel dimensions,
        // so the locked width/height ratio in normalized space is the target aspect ratio adjusted by the
        // source's own aspect ratio -- not TargetAspectRatio directly.
        var sourceAspect = SourceBitmap!.PixelSize.Width / (double)SourceBitmap.PixelSize.Height;
        var lockRatio = TargetAspectRatio / sourceAspect;

        var dx = pointerNormX - _resizeAnchor.X;
        var dy = pointerNormY - _resizeAnchor.Y;

        // Dominant-axis trick: compute the candidate size implied by each axis, keep whichever is larger so
        // the rect tracks the pointer instead of lagging on one axis.
        var widthFromDx = Math.Abs(dx);
        var heightForThat = widthFromDx / lockRatio;
        var heightFromDy = Math.Abs(dy);
        var widthForThat = heightFromDy * lockRatio;

        var (newWidth, newHeight) = widthFromDx >= widthForThat
            ? (widthFromDx, heightForThat)
            : (widthForThat, heightFromDy);

        newWidth = Math.Max(MinNormalizedExtent, newWidth);
        newHeight = Math.Max(MinNormalizedExtent, newHeight);

        // Clamp to [0,1] on both axes, scaling both dimensions down together so the aspect ratio stays locked.
        var maxWidthBySide = dx >= 0 ? 1 - _resizeAnchor.X : _resizeAnchor.X;
        var maxHeightBySide = dy >= 0 ? 1 - _resizeAnchor.Y : _resizeAnchor.Y;
        var overflowScale = Math.Min(1.0, Math.Min(maxWidthBySide / newWidth, maxHeightBySide / newHeight));
        if (overflowScale < 1.0)
        {
            newWidth *= overflowScale;
            newHeight *= overflowScale;
        }

        var x = dx >= 0 ? _resizeAnchor.X : _resizeAnchor.X - newWidth;
        var y = dy >= 0 ? _resizeAnchor.Y : _resizeAnchor.Y - newHeight;

        return new NormalizedRect(x, y, newWidth, newHeight);
    }

    private static DragMode HitTestHandle(Point point, Rect rectControlSpace)
    {
        if (IsNear(point, rectControlSpace.TopLeft))
        {
            return DragMode.TopLeft;
        }

        if (IsNear(point, rectControlSpace.TopRight))
        {
            return DragMode.TopRight;
        }

        if (IsNear(point, rectControlSpace.BottomLeft))
        {
            return DragMode.BottomLeft;
        }

        if (IsNear(point, rectControlSpace.BottomRight))
        {
            return DragMode.BottomRight;
        }

        return DragMode.None;
    }

    private static bool IsNear(Point a, Point b) =>
        Math.Abs(a.X - b.X) <= HandleHitTolerance && Math.Abs(a.Y - b.Y) <= HandleHitTolerance;

    private (double DisplayedWidth, double DisplayedHeight, double OffsetX, double OffsetY) GetImageLayout()
    {
        var bitmap = SourceBitmap!;
        var scale = Math.Min(Bounds.Width / bitmap.PixelSize.Width, Bounds.Height / bitmap.PixelSize.Height);
        var displayedWidth = bitmap.PixelSize.Width * scale;
        var displayedHeight = bitmap.PixelSize.Height * scale;
        var offsetX = (Bounds.Width - displayedWidth) / 2;
        var offsetY = (Bounds.Height - displayedHeight) / 2;
        return (displayedWidth, displayedHeight, offsetX, offsetY);
    }

    private (double X, double Y) ToNormalized(Point controlPoint)
    {
        var (displayedWidth, displayedHeight, offsetX, offsetY) = GetImageLayout();
        var x = Math.Clamp((controlPoint.X - offsetX) / displayedWidth, 0, 1);
        var y = Math.Clamp((controlPoint.Y - offsetY) / displayedHeight, 0, 1);
        return (x, y);
    }

    private Rect ToControlSpace(NormalizedRect rect)
    {
        var (displayedWidth, displayedHeight, offsetX, offsetY) = GetImageLayout();
        return new Rect(
            offsetX + rect.X * displayedWidth,
            offsetY + rect.Y * displayedHeight,
            rect.Width * displayedWidth,
            rect.Height * displayedHeight);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (SourceBitmap is null)
        {
            return;
        }

        var rect = ToControlSpace(NormalizedRect);

        var strokePen = new Pen(Brushes.DodgerBlue, 2);
        context.DrawRectangle(null, strokePen, rect);

        foreach (var corner in new[] { rect.TopLeft, rect.TopRight, rect.BottomLeft, rect.BottomRight })
        {
            var handleRect = new Rect(corner.X - HandleSize / 2, corner.Y - HandleSize / 2, HandleSize, HandleSize);
            context.DrawRectangle(Brushes.DodgerBlue, null, handleRect);
        }
    }
}
