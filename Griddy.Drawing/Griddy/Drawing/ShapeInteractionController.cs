using Griddy.Drawing.Shapes;
using System.Drawing.Drawing2D;

namespace Griddy.Drawing;

/// <summary>
/// 形状交互控制器，处理鼠标事件（选中、拖拽、旋转、调整大小等）
/// </summary>
public class ShapeInteractionController
{
    private ShapeCollection _shapes;
    private Shape? _activeShape;
    private Shape.HandleType _activeHandle = Shape.HandleType.None;
    private Point _lastMousePosition;
    private Point _dragStartPosition;
    private float _initialAngle = 0f; // 旋转开始时的角度
    private bool _isDragging = false;
    private bool _isRotating = false;
    private bool _isResizing = false;

    /// <summary>
    /// 当前选中的形状
    /// </summary>
    public Shape? SelectedShape => _activeShape;

    /// <summary>
    /// 是否正在交互中（拖拽、旋转、调整大小）
    /// </summary>
    public bool IsInteracting => _isDragging || _isRotating || _isResizing;

    /// <summary>
    /// 形状集合
    /// </summary>
    public ShapeCollection Shapes => _shapes;

    /// <summary>
    /// 选择改变事件
    /// </summary>
    public event EventHandler<Shape?>? SelectionChanged;

    /// <summary>
    /// 需要重绘事件
    /// </summary>
    public event EventHandler? InvalidateRequested;

    public ShapeInteractionController(ShapeCollection shapes)
    {
        _shapes = shapes ?? throw new ArgumentNullException(nameof(shapes));
    }

    /// <summary>
    /// 处理鼠标按下事件
    /// </summary>
    public void HandleMouseDown(Point location, MouseButtons button)
    {
        if (button != MouseButtons.Left) return;

        _lastMousePosition = location;
        _dragStartPosition = location;

        // 从后往前查找（后绘制的在上层）
        Shape? hitShape = null;
        Shape.HandleType hitHandle = Shape.HandleType.None;

        for (int i = _shapes.Count - 1; i >= 0; i--)
        {
            var shape = _shapes[i];
            if (!shape.Visible) continue;

            if (shape.HitTest(location, out var handleType))
            {
                hitShape = shape;
                hitHandle = handleType;
                break;
            }
        }

        // 处理选中
        if (hitShape != null)
        {
            // 清除之前的选中状态
            if (_activeShape != null && _activeShape != hitShape)
            {
                _activeShape.IsSelected = false;
            }

            _activeShape = hitShape;
            _activeShape.IsSelected = true;
            _activeHandle = hitHandle;

            // 开始交互
            if (hitHandle == Shape.HandleType.Rotate)
            {
                _isRotating = true;
                _initialAngle = _activeShape.Angle; // 保存初始角度
            }
            else if (hitHandle != Shape.HandleType.None && hitHandle != Shape.HandleType.Move)
            {
                _isResizing = true;
            }
            else if (hitHandle == Shape.HandleType.Move)
            {
                _isDragging = true;
            }

            OnSelectionChanged();
        }
        else
        {
            // 点击空白处，取消选中
            if (_activeShape != null)
            {
                _activeShape.IsSelected = false;
                _activeShape = null;
                OnSelectionChanged();
            }
        }

        RequestInvalidate();
    }

    /// <summary>
    /// 处理鼠标移动事件
    /// </summary>
    public void HandleMouseMove(Point location, Control? control = null)
    {
        // 更新鼠标光标
        UpdateCursor(location, control);

        // 不再使用悬停高亮（避免鼠标经过就显示控制框）

        // 处理交互
        if (_isDragging || _isRotating || _isResizing)
        {
            if (_activeShape != null)
            {
                if (_isRotating)
                {
                    // 旋转：基于起始位置和当前位置计算角度差
                    // 先恢复初始角度，然后计算新的角度
                    _activeShape.Angle = _initialAngle;
                    _activeShape.ApplyManipulation(_activeHandle, _dragStartPosition, location);
                }
                else
                {
                    // 移动和调整大小：基于上一次位置计算增量
                    _activeShape.ApplyManipulation(_activeHandle, _lastMousePosition, location);
                }
                _lastMousePosition = location;
                RequestInvalidate();
            }
        }
    }

    /// <summary>
    /// 处理鼠标抬起事件
    /// </summary>
    public void HandleMouseUp(Point location, MouseButtons button)
    {
        if (button != MouseButtons.Left) return;

        _isDragging = false;
        _isRotating = false;
        _isResizing = false;
        _activeHandle = Shape.HandleType.None;

        RequestInvalidate();
    }

    /// <summary>
    /// 更新鼠标光标
    /// </summary>
    private void UpdateCursor(Point location, Control? control)
    {
        if (control == null) return;

        Cursor cursor = Cursors.Default;

        if (_isRotating)
        {
            // 旋转时使用十字光标，更符合旋转操作
            cursor = Cursors.Cross;
        }
        else if (_isResizing)
        {
            cursor = GetResizeCursor(_activeHandle, _activeShape);
        }
        else if (_isDragging)
        {
            cursor = Cursors.SizeAll;
        }
        else
        {
            // 检查当前鼠标位置下的控制柄
            for (int i = _shapes.Count - 1; i >= 0; i--)
            {
                var shape = _shapes[i];
                if (!shape.Visible) continue;

                if (shape.HitTest(location, out var handleType))
                {
                    if (handleType == Shape.HandleType.Rotate)
                    {
                        // 旋转控制柄使用十字光标
                        cursor = Cursors.Cross;
                    }
                    else if (handleType != Shape.HandleType.None && handleType != Shape.HandleType.Move)
                    {
                        cursor = GetResizeCursor(handleType, shape);
                    }
                    else if (handleType == Shape.HandleType.Move)
                    {
                        cursor = Cursors.SizeAll;
                    }
                    break;
                }
            }
        }

        if (control.Cursor != cursor)
        {
            control.Cursor = cursor;
        }
    }

    /// <summary>
    /// 获取调整大小光标（考虑旋转角度）
    /// </summary>
    private Cursor GetResizeCursor(Shape.HandleType handleType, Shape? shape = null)
    {
        if (shape == null || Math.Abs(shape.Angle) < float.Epsilon)
        {
            // 没有旋转，使用标准光标
            return GetResizeCursorForHandle(handleType);
        }

        // 获取控制柄的原始方向角度
        float handleAngle = GetHandleAngle(handleType);
        if (handleAngle < 0) return Cursors.Default; // 无效的控制柄类型

        // 计算旋转后的总角度
        float totalAngle = handleAngle + shape.Angle;
        
        // 规范化角度到 0-360 度
        while (totalAngle >= 360) totalAngle -= 360;
        while (totalAngle < 0) totalAngle += 360;

        // 根据总角度选择最接近的光标方向
        // 将角度映射到8个方向：N(0), NE(45), E(90), SE(135), S(180), SW(225), W(270), NW(315)
        float normalizedAngle = totalAngle;
        
        // 找到最接近的方向（考虑45度的容差）
        if (normalizedAngle <= 22.5f || normalizedAngle > 337.5f)
            return Cursors.SizeNS; // N/S
        else if (normalizedAngle <= 67.5f)
            return Cursors.SizeNESW; // NE/SW
        else if (normalizedAngle <= 112.5f)
            return Cursors.SizeWE; // E/W
        else if (normalizedAngle <= 157.5f)
            return Cursors.SizeNWSE; // SE/NW
        else if (normalizedAngle <= 202.5f)
            return Cursors.SizeNS; // S/N
        else if (normalizedAngle <= 247.5f)
            return Cursors.SizeNESW; // SW/NE
        else if (normalizedAngle <= 292.5f)
            return Cursors.SizeWE; // W/E
        else // 292.5 - 337.5
            return Cursors.SizeNWSE; // NW/SE
    }

    /// <summary>
    /// 获取控制柄的原始方向角度（度）
    /// </summary>
    private float GetHandleAngle(Shape.HandleType handleType)
    {
        return handleType switch
        {
            Shape.HandleType.ResizeN => 0f,      // 上
            Shape.HandleType.ResizeNE => 45f,    // 右上
            Shape.HandleType.ResizeE => 90f,     // 右
            Shape.HandleType.ResizeSE => 135f,   // 右下
            Shape.HandleType.ResizeS => 180f,    // 下
            Shape.HandleType.ResizeSW => 225f,   // 左下
            Shape.HandleType.ResizeW => 270f,    // 左
            Shape.HandleType.ResizeNW => 315f,   // 左上
            _ => -1f // 无效
        };
    }

    /// <summary>
    /// 获取标准调整大小光标（不考虑旋转）
    /// </summary>
    private Cursor GetResizeCursorForHandle(Shape.HandleType handleType)
    {
        return handleType switch
        {
            Shape.HandleType.ResizeN or Shape.HandleType.ResizeS => Cursors.SizeNS,
            Shape.HandleType.ResizeE or Shape.HandleType.ResizeW => Cursors.SizeWE,
            Shape.HandleType.ResizeNE or Shape.HandleType.ResizeSW => Cursors.SizeNESW,
            Shape.HandleType.ResizeNW or Shape.HandleType.ResizeSE => Cursors.SizeNWSE,
            _ => Cursors.Default
        };
    }

    /// <summary>
    /// 更新悬停状态
    /// </summary>
    private void UpdateHoverState(Point location)
    {
        bool hoverChanged = false;

        // 清除所有悬停状态
        foreach (var shape in _shapes)
        {
            if (shape.IsHovered)
            {
                shape.IsHovered = false;
                hoverChanged = true;
            }
        }

        // 设置新的悬停状态
        for (int i = _shapes.Count - 1; i >= 0; i--)
        {
            var shape = _shapes[i];
            if (!shape.Visible) continue;

            if (shape.HitTest(location))
            {
                shape.IsHovered = true;
                hoverChanged = true;
                break;
            }
        }

        if (hoverChanged)
        {
            RequestInvalidate();
        }
    }

    /// <summary>
    /// 清除选中状态
    /// </summary>
    public void ClearSelection()
    {
        if (_activeShape != null)
        {
            _activeShape.IsSelected = false;
            _activeShape = null;
            OnSelectionChanged();
            RequestInvalidate();
        }
    }

    /// <summary>
    /// 选中指定形状
    /// </summary>
    public void SelectShape(Shape? shape)
    {
        if (_activeShape == shape) return;

        if (_activeShape != null)
        {
            _activeShape.IsSelected = false;
        }

        _activeShape = shape;
        if (_activeShape != null)
        {
            _activeShape.IsSelected = true;
        }

        OnSelectionChanged();
        RequestInvalidate();
    }

    /// <summary>
    /// 删除选中的形状
    /// </summary>
    public bool DeleteSelectedShape()
    {
        if (_activeShape != null && _shapes.Contains(_activeShape))
        {
            _shapes.Remove(_activeShape);
            var removed = _activeShape;
            _activeShape = null;
            OnSelectionChanged();
            RequestInvalidate();
            return true;
        }
        return false;
    }

    /// <summary>
    /// 在指定位置查找形状
    /// </summary>
    public Shape? FindShapeAt(Point location)
    {
        for (int i = _shapes.Count - 1; i >= 0; i--)
        {
            var shape = _shapes[i];
            if (!shape.Visible) continue;

            if (shape.HitTest(location))
            {
                return shape;
            }
        }
        return null;
    }

    /// <summary>
    /// 触发选择改变事件
    /// </summary>
    protected virtual void OnSelectionChanged()
    {
        SelectionChanged?.Invoke(this, _activeShape);
    }

    /// <summary>
    /// 请求重绘
    /// </summary>
    protected virtual void RequestInvalidate()
    {
        InvalidateRequested?.Invoke(this, EventArgs.Empty);
    }
}

