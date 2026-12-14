using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using System;

using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using DirOpusReImagined.FileSystem.Rclone;

namespace DirOpusReImagined
{
    /// <summary>Payload carried by an intra-app panel-to-panel file drag.</summary>
    public sealed class InternalDragPayload
    {
        public string SourcePath = "";
        public List<AFileEntry> Entries = new();
    }

    /// <summary>
    /// A file-operation verb requested from the keyboard on the active panel. The host maps each
    /// to the same action as the corresponding toolbar button, choosing the direction from which
    /// panel raised it (the sender).
    /// </summary>
    public enum GridVerb
    {
        Rename,
        Copy,
        Move,
        NewFolder,
        Delete,
        View,
        PreviewToggle,
        Refresh,
        Undo,
        Checksums,
        RecentFolders,
        GoToLinkTarget,
        MakeLink,
        NextButtonBank,
        PreviousButtonBank,
        CompareFiles,
        FlatView,
        FindDuplicates,
        SavedFilters,
        CommandPalette,
        SetAttributes,
        DiskUsage,
        EditLabels,
        ImageTools,
        SplitFile,
        JoinFiles,
        SyncBrowse,
        CopyToClipboard,
        CutToClipboard,
        PasteFromClipboard,
        FolderSizes,
        ExportListing,
        FolderRules,
        Catalogues,
        SecureDelete,
        GoToFolder,
        Bookmark1, Bookmark2, Bookmark3, Bookmark4, Bookmark5, Bookmark6, Bookmark7, Bookmark8, Bookmark9,
        CommandLine,
        FolderTree,
        SyncJobs,
        ReplaceInFiles,
        Trash,
        Slideshow,
        HexEditor,
        MediaTools,
        Devices,
        ConnectServer,
        LinuxServers,
        DesktopIntegration,
        CheckUpdates,
        SystemTags,
        RunScript,
        PreviousVersions,
        SimilarPhotos,
        PhotoPrivacy,
        PdfTools,
        ExtractHere,
        TestArchive,
        AdminDelete,
        AdminCopy,
        AdminMove,
        AdminRename,
        AdminNewFolder,
        CopyShareLink,
        Settings
    }

    /// <summary>How a panel lays out its entries: a detail list (columns) or a grid of thumbnails.</summary>
    public enum GridViewMode
    {
        List,
        Thumbnails
    }

    /// <summary>A folder-tab action requested on the active panel via a keyboard shortcut.</summary>
    public enum TabAction
    {
        New,
        Close,
        Next,
        Previous
    }

    /// <summary>
    /// A wildcard-selection action requested on the active panel. Select/Deselect need a pattern
    /// (the host prompts for one); Invert is immediate.
    /// </summary>
    public enum SelectionAction
    {
        SelectByPattern,
        DeselectByPattern,
        Invert
    }

    /// <summary>Files dropped onto a panel from another program: their full paths, the folder row they landed on, and whether Shift (move) was held.</summary>
    public sealed class OutsideFilesDroppedEventArgs : EventArgs
    {
        public List<string> Paths = new();
        public string TargetSubfolder = "";
        public bool Move;
    }

    /// <summary>Raised when files are dropped onto a panel. Carries the dragged entries, the source
    /// folder they came from, and the hovered destination subfolder name (empty = drop into the
    /// panel's current directory). The host resolves the actual destination path from its own
    /// authoritative panel path so the drop never depends on the grid's cached source path.</summary>
    public sealed class FilesDroppedEventArgs : EventArgs
    {
        public List<AFileEntry> Entries = new();
        public string SourcePath = "";
        public string TargetSubfolder = "";
        public bool Move;
    }

    /// <summary>
    /// Represents a data grid control for Avalonia.
    /// </summary>
    public partial class TaiDataGrid : UserControl
    {
        #region Private Variables

        /// <summary>
        /// The title of the grid control for Avalonia.
        /// </summary>
        private string _gridTitle = "The Grid Control for Avalonia";

        /// <summary>
        /// The font size for the grid title.
        /// </summary>
        private int _gridTitleFontSize = 20;

        /// The height of the grid title.
        /// /
        private int _gridTitleHeight = 10;

        /// <summary>
        /// The size of the line label.
        /// </summary>
        private int _theLineLabelSize = 10;
        
        ///<summary>
        /// The size of the data label.
        /// </summary>
        private int _theDataLabelSize = 10;

        /// <summary>
        /// Represents the brush used as the background for a grid.
        /// </summary>
        private IBrush _gridBackground = Brushes.Cornsilk;

        /// <summary>
        /// Gets or sets the brush used to draw the outline of a grid cell.
        /// </summary>
        private IBrush _gridCellOutline = Brushes.Black;

        /// <summary>
        /// The brush used to color the content of a grid cell.
        /// </summary>
        private IBrush _gridCellContentBrush = Brushes.Black;

        /// <summary>
        /// Represents the brush used to fill the cells of a grid.
        /// </summary>
        private IBrush _gridCellBrush = Brushes.Wheat;

        /// <summary>
        /// The brush used to highlight the background color of a grid cell.
        /// </summary>
        private IBrush _gridCellHighlightBrush = Brushes.LightBlue;

        /// <summary>
        /// The brush used to color the selected item in a grid.
        /// </summary>
        private IBrush _gridSelectedItemBrush = Brushes.AliceBlue;

        /// <summary>Brush marking the folder row highlighted as a drop target during a drag.</summary>
        private IBrush _gridDropTargetBrush = Brushes.Gold;

        /// <summary>
        /// Brush used to highlight the content of a grid cell.
        /// </summary>
        private IBrush _gridCellHighlightContentBrush = Brushes.Black;

        /// <summary>
        /// The brush used for the title of the grid.
        /// </summary>
        private IBrush _gridTitleBrush = Brushes.White;

        /// <summary>
        /// The brush used to paint the headers of the grid.
        /// </summary>
        private IBrush _gridHeaderBrush = Brushes.DarkBlue;

        /// <summary>
        /// Background color of the grid title.
        /// </summary>
        private IBrush _gridTitleBackground = Brushes.Blue;

        /// <summary>
        /// Represents the background brush used for the grid header.
        /// </summary>
        private IBrush _gridHeaderBackground = Brushes.Cyan;

        // Compare-state row backgrounds (resolved from theme tokens in ApplyTheme).
        private IBrush _compareUnique       = Brushes.LightGreen;
        private IBrush _compareNewer        = Brushes.LightSkyBlue;
        private IBrush _compareOlder        = Brushes.Gainsboro;
        private IBrush _compareDifferent    = Brushes.Khaki;
        private IBrush _compareInaccessible = Brushes.LightCoral;

        /// <summary>
        /// Represents the typeface used for the grid titles.
        /// </summary>
        private Typeface _gridTitleTypeface = new Typeface("Arial", FontStyle.Normal, FontWeight.Bold);

        /// <summary>
        /// Represents the Typeface used for grid header in the application.
        /// </summary>
        private Typeface _gridHeaderTypeface = new Typeface("Arial");

        /// <summary>
        /// The variable _gridTypeface is of type Typeface and is used to define the typeface or font used for the grid.
        /// </summary
        private Typeface _gridTypeface = new Typeface("Arial");

        /// <summary>
        /// The font size of the header in the grid.
        /// </summary>
        /// <remarks>
        /// This variable represents the font size in points (pt) used for the header in the grid.
        /// The default value is 14.
        /// </remarks>
        private int _gridheaderFontSize = 14;

        /// <summary>
        /// Represents the font size for the grid
        /// </summary>
        /// <remarks>
        /// This private variable holds the font size value for the grid.
        /// The default value is 12.
        /// </remarks>
        private int _gridFontSize = 12;

        /// <summary>
        /// Whether or not to show the crosshairs.
        /// </summary>
        private bool _showCrossHairs = true;

        /// <summary>
        /// Represents the brush used for drawing the crosshair.
        /// </summary>
        private IBrush _crossHairBrush = Brushes.Red;

        /// <summary>
        /// Represents the width of the grid.
        /// </summary>
        private int _gridWidth = 800;

        /// <summary>
        /// The height of the grid in pixels.
        /// </summary>
        private int _gridHeight = 300;

        /// <summary>
        /// Represents the number of pixels by which the grid is shifted along the x-axis.
        /// </summary>
        private int _gridXShift;

        /// <summary>
        /// Represents the shift of the grid in the Y-direction.
        /// </summary>
        private int _gridYShift;

        /// <summary>
        /// Represents the last known position of an object.
        /// </summary>
        private Point _lastPosition;

        /// <summary>
        /// The current X coordinate of the mouse cursor.
        /// </summary>
        private int _curMouseX;

        /// <summary>
        /// Represents the current Y-coordinate of the mouse. </summary>
        /// <value>
        /// The current Y-coordinate of the mouse. </value>
        /// /
        private int _curMouseY;

        /// <summary>
        /// Represents the current mouse row.
        /// </summary>
        private int _curMouseRow;

        /// <summary>
        /// Represents the current column position of the mouse cursor.
        /// </summary>
        private int _curMouseCol;

        /// <summary>
        /// Indicates whether the mouse pointer is in control of a specific control.
        /// </summary>
        private bool _mouseInControl;

        /// <summary>
        /// The scroll multiplier determines the rate at which scrolling occurs.
        /// </summary>
        private int _scrollMultiplier = 3;

        /// <summary>
        /// This variable indicates whether the rendering is currently suspended.
        /// </summary>
        private bool _suspendRendering;

        /// <summary>
        /// Determines whether the cells in a container should automatically adjust their size to fit the content.
        /// </summary>
        private bool _autosizeCellsToContents = true;

        /// <summary>
        /// Flag indicating whether the object should be populated with test data.
        /// </summary>
        private bool _populateWithTestData;

        /// <summary>
        /// The height of the header and title in the grid.
        /// </summary>
        private int _gridHeaderAndTitleHeight;


        /// <summary>
        /// Represents a list of objects stored in the private variable _items.
        /// </summary>
        private List<object> _items = new List<object>();

        /// <summary>
        /// The selected items stored in a list.
        /// </summary>
        private List<object> _selecteditems = new List<object>();

        #region Thumbnail (icon) view

        private GridViewMode _viewMode = GridViewMode.List;

        /// <summary>Whether the panel renders a detail list or a grid of thumbnails. Setting it
        /// resets the vertical scroll (the two modes interpret it differently) and redraws.</summary>
        public GridViewMode ViewMode
        {
            get => _viewMode;
            set
            {
                if (_viewMode == value) return;
                _viewMode = value;
                _gridYShift = 0;
                TheVerticleScrollBar.Value = 0;
                ReRender();
            }
        }

        /// <summary>Decode/display width of a thumbnail image, in px. Tiles are laid out around it.</summary>
        public int ThumbnailSize = 96;

        // Layout metrics computed by RenderThumbnails and read by hit-testing / scrolling / keyboard
        // navigation. In Thumbnails mode _gridYShift is reused as the first visible TILE ROW index.
        private int _thumbCols = 1;
        private int _thumbTileW = 112;
        private int _thumbTileH = 140;
        private int _thumbRows = 0;
        private int _thumbVisibleRows = 1;

        #endregion

        #region Keyboard Navigation

        /// <summary>
        /// Index into <see cref="_items"/> of the keyboard "cursor" (focused row).
        /// This is independent of both the mouse hover row and the selection: it tracks
        /// where the arrow keys are pointing. -1 means no cursor yet.
        /// </summary>
        private int _cursorIndex = -1;

        /// <summary>Anchor row for future Shift-extend range selection (Phase 2).</summary>
        private int _anchorIndex = -1;

        // Type-ahead: typed characters accumulate into a buffer that jumps the cursor to the first
        // matching row; the buffer resets after a short idle gap.
        private string _typeAheadBuffer = "";
        private DateTime _lastTypeAhead = DateTime.MinValue;
        private const double TypeAheadTimeoutMs = 900;

        /// <summary>Outline brush drawn around the row that currently holds the keyboard cursor.</summary>
        private IBrush _gridCursorBrush = Brushes.DodgerBlue;

        /// <summary>
        /// The folder this panel shows in flat view (every file below it in one list, named by its
        /// path relative to the folder), or null for the normal view. Listing any other folder turns
        /// flat view off.
        /// </summary>
        public string? FlatRoot { get; set; }

        /// <summary>True when the last flat listing stopped at <see cref="FileUtility.FlatViewLimit"/> files.</summary>
        public bool FlatTruncated { get; set; }

        /// <summary>True when this grid is the active panel (has keyboard focus); drives the frame.</summary>
        private bool _isActivePanel;

        /// <summary>
        /// Name of the column the list is sorted by (a property name such as "FileSize"), for the
        /// header ▲/▼ indicator, or null. A name rather than a position, so it stays right when
        /// columns are hidden.
        /// </summary>
        public string? SortColumnName { get; set; }

        // ---- column visibility ----

        /// <summary>The column that can't be hidden: without it the rows can't be told apart.</summary>
        public const string AlwaysShownColumn = "Name";

        private readonly HashSet<string> _hiddenColumns = new(StringComparer.Ordinal);
        private Type? _visibleFor;
        private PropertyInfo[] _visibleProperties = Array.Empty<PropertyInfo>();

        /// <summary>Names (property names) of the columns currently hidden.</summary>
        public IReadOnlyCollection<string> HiddenColumns => _hiddenColumns;

        /// <summary>Hides exactly these columns (by property name) and redraws. "Name" is never hidden.</summary>
        public void SetHiddenColumns(IEnumerable<string> names)
        {
            _hiddenColumns.Clear();
            foreach (var n in names)
                if (!string.IsNullOrWhiteSpace(n) && n.Trim() != AlwaysShownColumn) _hiddenColumns.Add(n.Trim());
            _visibleFor = null;
            ReRender();
        }

        public bool IsColumnVisible(string name) => !_hiddenColumns.Contains(name);

        /// <summary>
        /// Columns that only appear when some row has something in them (Tags, Git), so folders
        /// without labels or outside a git work tree look as they always did.
        /// </summary>
        public static readonly string[] OptionalColumns = { nameof(AFileEntry.Tags), nameof(AFileEntry.Git) };

        private bool AnyValueIn(PropertyInfo p)
        {
            foreach (var item in _items)
                if (item is AFileEntry && p.GetValue(item) is string { Length: > 0 }) return true;
            return false;
        }

        /// <summary>Call after changing rows' Tags or Git text, so those columns appear or go and the rows redraw.</summary>
        public void RefreshOptionalColumns()
        {
            _visibleFor = null;
            ReRender();
        }

        /// <summary>
        /// The properties shown as columns for items of <paramref name="t"/>, in order. Every column
        /// loop (measuring, drawing, hit-testing) goes through this, so a column index always means
        /// the same column everywhere.
        /// </summary>
        private PropertyInfo[] VisibleProperties(Type t)
        {
            if (_visibleFor != t)
            {
                _visibleProperties = t.GetProperties()
                    .Where(p => !_hiddenColumns.Contains(p.Name))
                    .Where(p => !OptionalColumns.Contains(p.Name) || AnyValueIn(p))
                    .ToArray();
                _visibleFor = t;
            }
            return _visibleProperties;
        }

        /// <summary>The property names of the columns as currently shown, in order.</summary>
        public IReadOnlyList<string> ShownColumns()
            => VisibleProperties(typeof(AFileEntry)).Select(p => p.Name).ToList();

        /// <summary>The property name of the column at <paramref name="index"/> as currently shown, or null.</summary>
        public string? ColumnNameAt(int index)
        {
            if (_items.Count == 0 || index < 0) return null;
            var props = VisibleProperties(_items[0].GetType());
            return index < props.Length ? props[index].Name : null;
        }

        /// <summary>Direction of the current sort, for the header indicator glyph.</summary>
        public bool SortAscending { get; set; } = true;

        /// <summary>Raised when the user clicks a column header; carries the 0-based column index.</summary>
        public event EventHandler<int> GridHeaderClicked;

        /// <summary>Raised when the user right-clicks a column header; carries the 0-based column index.</summary>
        public event EventHandler<int> GridHeaderRightClicked;

        /// <summary>Frame brush drawn around the whole grid when it is the active panel.</summary>
        private IBrush _activePanelBrush = Brushes.DodgerBlue;

        #endregion

        #region Drag and Drop

        /// <summary>Private clipboard format for intra-app panel-to-panel drags.</summary>
        /// <remarks>
        /// This format carries an <see cref="InternalDragPayload"/> object, so the drag/drop code
        /// below still uses the obsolete <c>DataObject</c> / <c>DragEventArgs.Data</c> API. Avalonia's
        /// replacement <c>DataTransfer</c> API can only express custom formats over <c>string</c> or
        /// <c>byte[]</c> (<c>DataFormat.CreateStringApplicationFormat</c> /
        /// <c>CreateBytesApplicationFormat</c>) - there is no public way to build a
        /// <c>DataFormat&lt;InternalDragPayload&gt;</c> - so migrating would mean serializing the
        /// payload or handing it over out-of-band. Revisit if Avalonia adds an object-typed
        /// application format. The obsolete API remains functional in Avalonia 11.3.x.
        /// </remarks>
        public const string InternalDragFormat = "application/x-diropus-entries";

        /// <summary>How far the pointer must move (px) after a press before a drag begins.</summary>
        private const double DragThreshold = 4.0;

        // Drag-initiation state, captured on pointer-press and consumed by pointer-move.
        private Point _pressPoint;
        private object _pressedItemForDrag;
        private List<object> _prePressSelection = new List<object>();
        private bool _maybeDragging;
        private bool _isDragging;

        // The folder row currently highlighted as a drop target (null = drop into the current dir).
        private object _dropHighlightItem;

        // Floating "Copy"/"Move" badge shown next to the cursor while a drag hovers this panel.
        private string _dragIndicatorText;
        private int _dragIndicatorX = -1;
        private int _dragIndicatorY = -1;

        // Move (Shift) vs Copy as last seen by DragOver; the drop uses this so the outcome matches
        // the badge the user saw at the moment of release.
        private bool _lastDragOverMove;

        /// <summary>The panel's current directory (local path or cloud URI). Set by the host so a
        /// drag knows where its items come from and a drop knows where they land.</summary>
        public string SourcePath { get; set; } = "";

        /// <summary>Raised when a valid internal file drop completes on this panel.</summary>
        public event EventHandler<FilesDroppedEventArgs> FilesDropped;

        /// <summary>Raised when files are dropped onto the panel from another program.</summary>
        public event EventHandler<OutsideFilesDroppedEventArgs>? OutsideFilesDropped;

        /// <summary>Set by the host: the system file items for rows being dragged out of the panel (none for archive or cloud rows).</summary>
        public Func<IReadOnlyList<AFileEntry>, Task<List<Avalonia.Platform.Storage.IStorageItem>>>? OutsideDragItems { get; set; }

        #endregion

        /// <summary>
        /// Represents an array of column widths.
        /// </summary>
        private int[] _colWidths;

        /// <summary>
        /// Represents an array of integers that stores the heights of rows.
        /// </summary>
        private int[] _rowHeights;

        /// <summary>
        /// Represents the number of grid rows.
        /// </summary>
        private int _gridRows;

        /// <summary>
        /// The number of columns in the grid.
        /// </summary>
        private int _gridCols;

        /// <summary>
        /// Represents the item currently being hovered over by the mouse cursor.
        /// </summary>
        private object _itemUnderMouse = null;

        /// <summary>
        /// Indicates whether the current context is in design mode.
        /// </summary>
        private bool _inDesignMode;

        /// <summary>
        /// Represents the item currently under the mouse cursor on a grid.
        /// </summary>
        public GridHoverItem TheItemUnderTheMouse = new GridHoverItem();

        /// <summary>
        /// Represents the last item that was being hovered by the mouse in a grid.
        /// </summary>
        public GridHoverItem TheItemUnderTheMouseLast = new GridHoverItem();

        /// <summary>
        /// The double-click timer used to determine if a double-click event has occurred.
        /// </summary>
        private DispatcherTimer _doubleClickTimer;

        /// <summary>
        /// The private variable used to keep track of the number of clicks.
        /// </summary>
        private int _clickCounter;

        /// <summary>
        /// Represents a check mark bitmap used for marking a selection or completion.
        /// </summary>
        private Bitmap _checkMark;

        /// <summary>
        /// Represents a private variable storing a red "X" bitmap.
        /// </summary>
        private Bitmap _redX;

        /// <summary>
        /// Represents a private member variable of type Bitmap, used to store an image of a folder.
        /// </summary>
        private Bitmap _folder;

        /// <summary>
        /// Represents a private variable holding a Bitmap object.
        /// </summary>
        private Bitmap _file;

        /// <summary>
        /// The private list of integers used to store the columns to justify in a table.
        /// </summary>
        // Names of the columns (property names) whose text is right-aligned.
        private HashSet<string> _justifyColumns = new(StringComparer.Ordinal);

        /// <summary>
        /// This private variable is a list of integers that stores the column indices to be truncated.
        /// </summary>
        // Names of the columns (property names) whose text is cut at _truncateColumnLength.
        private HashSet<string> _truncateColumns = new(StringComparer.Ordinal);

        /// <summary>
        /// The maximum number of characters for truncating a column in a data table.
        /// </summary>
        private int _truncateColumnLength = 30;

        /// The Backing Canvas as an attempt to double buffer rendering
        private Canvas BackingCanvas = null;

        /// True while the grid's context menu is open. The menu is anchored to TheCanvas, so any
        /// ReRender (which clears+rebuilds TheCanvas.Children) while it's open dismisses it — the
        /// menu flashes open then shut, most visibly on macOS. Pointer handlers skip ReRender while set.
        private bool _contextMenuOpen;

        /// <summary>Set when a right-click lands on a column header, to cancel the row context menu.</summary>
        private bool _suppressRowContextMenu;
        
        #endregion

        #region Constructor

        /// Constructor for TaiDataGrid class.
        /// Initializes the component and sets the initial properties of the data grid.
        /// /
        public TaiDataGrid()
        {
            InitializeComponent();

            _inDesignMode = Design.IsDesignMode;

            // The grid must be able to take keyboard focus for cursor navigation and to
            // signal (via GotFocus) which panel is active.
            Focusable = true;

            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;

            TheHorizontalScrollBar.Scroll += TheHorizontalScrollBar_scroll;
            TheVerticleScrollBar.Scroll += TheVerticleScrollBar_Scroll;

            PointerWheelChanged += OnPointerWheelChanged;

            PointerMoved += OnPointerMoved;
            PointerEntered += OnPointerEntered;
            PointerExited += OnPointerExited;
            PointerPressed += OnPointerPressed;
            PointerReleased += OnPointerReleased;

            // Accept files dragged from the other panel (or a folder row within this one).
            DragDrop.SetAllowDrop(this, true);
            AddHandler(DragDrop.DragOverEvent, OnDragOver);
            AddHandler(DragDrop.DropEvent, OnDrop);
            AddHandler(DragDrop.DragLeaveEvent, OnDragLeave);

            // Pull grid colors from the app's theme tokens once we're attached (so app resources are
            // reachable), and re-resolve whenever the Light/Dark variant changes.
            AttachedToVisualTree += (_, _) => ApplyTheme();
            ActualThemeVariantChanged += (_, _) => ApplyTheme();

            TheCanvas.PointerExited += OnPointerExited;

            // Track context-menu visibility so the pointer handlers below don't rebuild the canvas
            // out from under the open popup. Redraw once when it closes to restore hover state.
            GridContextMenu.Opened += (_, _) => _contextMenuOpen = true;
            GridContextMenu.Closed += (_, _) => { _contextMenuOpen = false; ReRender(); };
            // Suppress the row context menu when the right-click landed on a column header
            // (the host shows a sort menu there instead).
            GridContextMenu.Opening += (_, ev) =>
            {
                if (_suppressRowContextMenu) { ev.Cancel = true; _suppressRowContextMenu = false; }
                SystemTagsMenuItem.IsChecked = SystemTags.Enabled;
                SystemTagsMenuItem.IsVisible = SystemTags.Supported;
            };

            _doubleClickTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _doubleClickTimer.Tick += DoubleClickTimer_Tick;

            _checkMark = LoadImage(ImageStrings.CheckMark);
            _redX = LoadImage(ImageStrings.RedX);
            _folder = LoadImage(ImageStrings.Folder);
            _file = LoadImage(ImageStrings.Afile);

            _items.Clear();


            if (_populateWithTestData || _inDesignMode)
                PopulateTestData();

            ReRender();
        }

        #endregion

        #region Properties

        // this is the title of the grid
        /// <summary>
        /// Gets or sets the title for the grid control.
        /// </summary>
        /// <value>
        /// The title for the grid control.
        /// </value>
        /// <remarks>
        /// The default value for the <see cref="GridTitle"/> property is "The Grid Control for Avalonia".
        /// </remarks>
        [DefaultValue("The Grid Control for Avalonia")]
        public string GridTitle
        {
            get { return _gridTitle; }
            set
            {
                _gridTitle = value;
                ReRender();
            }
        }

        // this is the font size for the grid title
        /// <summary>
        /// Gets or sets the font size of the grid title.
        /// </summary>
        /// <value>
        /// The font size of the grid title.
        /// </value>
        /// <remarks>
        /// The default value is 20.
        /// Changing the font size will trigger a re-rendering of the grid.
        /// </remarks>
        [DefaultValue(20)]
        public int GridTitleFontSize
        {
            get { return _gridTitleFontSize; }
            set
            {
                _gridTitleFontSize = value;
                ReRender();
            }
        }

        // this is the font size for the grid headers (column names)
        /// <summary>
        /// Gets or sets the font size of the header in the grid.
        /// </summary>
        [DefaultValue(14)]
        public int GridHeaderFontSize
        {
            get { return _gridheaderFontSize; }
            set
            {
                _gridheaderFontSize = value;
                ReRender();
            }
        }

        // this is the font size for the grid contents
        /// <summary>
        /// Gets or sets the font size of the grid.
        /// </summary>
        /// <value>
        /// The font size of the grid.
        /// </value>
        [DefaultValue(12)]
        public int GridFontSize
        {
            get { return _gridFontSize; }
            set
            {
                _gridFontSize = value;
                ReRender();
            }
        }

        // this is the height of the grid title in pixels
        [DefaultValue(10)]
        public int GridTitleHeight
        {
            get { return _gridTitleHeight; }
            set
            {
                _gridTitleHeight = value;
                ReRender();
            }
        }

        // this is the brush used to render the Grid Background
        /// <summary>
        /// Gets or sets the background brush for the grid.
        /// </summary>
        /// <value>
        /// The background brush for the grid.
        /// </value>
        [DefaultValue("Cornsilk")]
        public IBrush GridBackground
        {
            get { return _gridBackground; }
            set
            {
                _gridBackground = value;
                ReRender();
            }
        }

        // this is the brush that will be used to render the grid title font
        /// <summary>
        /// Gets or sets the brush used for the title of the grid.
        /// </summary>
        /// <value>
        /// The brush used for the title of the grid. The default value is "White".
        /// </value>
        [DefaultValue("White")]
        public IBrush GridTitleBrush
        {
            get { return _gridTitleBrush; }
            set
            {
                _gridTitleBrush = value;
                ReRender();
            }
        }

        // this is the brush that will be used to render the grids title background
        /// <summary>
        /// Gets or sets the background color for the title of the grid.
        /// </summary>
        /// <value>
        /// The background color of the grid title.
        /// </value>
        /// <remarks>
        /// The default value is "Blue".
        /// The title background color will be updated automatically when the property value is set.
        /// </remarks>
        [DefaultValue("Blue")]
        public IBrush GridTitleBackground
        {
            get { return _gridTitleBackground; }
            set
            {
                _gridTitleBackground = value;
                ReRender();
            }
        }

        // this is the brush that will be used to render the grids headers (column names)
        /// <summary>
        /// Gets or sets the brush used for the header of the grid.
        /// </summary>
        /// <remarks>
        /// The default value is "DarkBlue".
        /// </remarks>
        [DefaultValue("DarkBlue")]
        public IBrush GridHeaderBrush
        {
            get { return _gridHeaderBrush; }
            set
            {
                _gridHeaderBrush = value;
                ReRender();
            }
        }

        // this is the brush that will be used to fill the grid header
        /// <summary>
        /// Gets or sets the background brush of the grid header.
        /// </summary>
        /// <value>
        /// The background brush of the grid header.
        /// </value>
        [DefaultValue("Cyan")]
        public IBrush GridHeaderBackground
        {
            get { return _gridHeaderBackground; }
            set
            {
                _gridHeaderBackground = value;
                ReRender();
            }
        }

        // this is the brush that will be used to outline the grid cells
        /// <summary>
        /// Gets or sets the outline color of a grid cell.
        /// </summary>
        /// <value>
        /// The outline color of a grid cell. The default value is "Black".
        /// </value>
        /// <remarks>
        /// This property specifies the color of the outline when rendering a grid cell.
        /// </remarks
        [DefaultValue("Black")]
        public IBrush GridCellOutline
        {
            get { return _gridCellOutline; }
            set
            {
                _gridCellOutline = value;
                ReRender();
            }
        }

        // this is the brush that will be used to fill the grid cells
        /// <summary>
        /// Gets or sets the brush used for rendering the grid cell.
        /// </summary>
        /// <remarks>
        /// The default value is "Wheat".
        /// </remarks>
        [DefaultValue("Wheat")]
        public IBrush GridCellBrush
        {
            get { return _gridCellBrush; }
            set
            {
                _gridCellBrush = value;
                ReRender();
            }
        }

        // Hovering over a cell will highlight its background with this brush
        /// <summary>
        /// Gets or sets the brush used to highlight the grid cell.
        /// </summary>
        /// <value>
        /// The brush used to highlight the grid cell.
        /// </value>
        /// <remarks>
        /// The default value is "LightBlue".
        /// </remarks>
        [DefaultValue("LightBlue")]
        public IBrush GridCellHighlightBrush
        {
            get { return _gridCellHighlightBrush; }
            set
            {
                GridCellHighlightBrush = value;
                ReRender();
            }
        }

        // Hovering over a cell will highlight its content with this brush
        /// <summary>
        /// Gets or sets the brush used to highlight the content of a grid cell.
        /// </summary>
        /// <value>
        /// The brush used to highlight the content of a grid cell. The default value is "Black".
        /// </value>
        [DefaultValue("Black")]
        public IBrush GridCellHighlightContentBrush
        {
            get { return _gridCellHighlightContentBrush; }
            set
            {
                _gridCellHighlightContentBrush = value;
                ReRender();
            }
        }

        // SelectedItems in the grid will be highlighted with this brush
        /// <summary>
        /// Gets or sets the brush used to highlight the selected item in the grid.
        /// </summary>
        /// <value>
        /// The brush used to highlight the selected item in the grid. The default value is "AliceBlue".
        /// </value>
        [DefaultValue("AliceBlue")]
        public IBrush GridSelectedItemBrush
        {
            get { return _gridSelectedItemBrush; }
            set
            {
                _gridSelectedItemBrush = value;
                ReRender();
            }
        }

        // this is the font definition for the grid title
        /// <summary>
        /// Gets or sets the typeface for the grid title.
        /// </summary>
        /// <value>
        /// The typeface for the grid title. The default value is "Arial, 12, Normal, Normal".
        /// </value>
        [DefaultValue("Arial, 12, Normal, Normal")]
        public Typeface GridTitleTypeface
        {
            get { return _gridTitleTypeface; }
            set
            {
                _gridTitleTypeface = value;
                ReRender();
            }
        }

        // this is the font definition for the grid contents
        /// <summary>
        /// Gets or sets the typeface used for rendering the grid.
        /// </summary>
        /// <remarks>
        /// The default value is "Arial, 12, Normal, Normal".
        /// </remarks>
        [DefaultValue("Arial, 12, Normal, Normal")]
        public Typeface GridTypeface
        {
            get { return _gridTypeface; }
            set
            {
                _gridTypeface = value;
                ReRender();
            }
        }

        // this is the font definition for the grid header
        /// <summary>
        /// Gets or sets the typeface for the grid header.
        /// </summary>
        /// <value>
        /// The typeface for the grid header.
        /// The default value is "Arial, 14, Normal, Normal".
        /// </value>
        [DefaultValue("Arial, 14, Normal, Normal")]
        public Typeface GridHeaderTypeface
        {
            get { return _gridHeaderTypeface; }
            set
            {
                _gridHeaderTypeface = value;
                ReRender();
            }
        }

        // This is the data that will be displayed in the grid
        /// <summary>
        /// Gets or sets the list of items.
        /// </summary>
        [DefaultValue(null)]
        public List<object> Items
        {
            get { return _items; }
            set
            {
                SuspendRendering = true;

                _items = value;
                _visibleFor = null;   // the optional columns depend on the rows
                _selecteditems.Clear();
                TheItemUnderTheMouse = new GridHoverItem();
                _gridXShift = 0;
                if (TheHorizontalScrollBar != null) TheHorizontalScrollBar.Value = 0;
                _gridYShift = 0;
                _cursorIndex = -1;
                _anchorIndex = -1;
                _typeAheadBuffer = "";

                // Reset the scroll thumb to the top for the new listing (keep it in sync with _gridYShift).
                if (TheVerticleScrollBar != null) TheVerticleScrollBar.Value = 0;

                SuspendRendering = false;

                ReRender();
            }
        }

        // This is the data that will be displayed in the grid as selected rows
        /// Gets or sets the selected items in the list.
        /// @value {List<object>} The items to be selected.
        [DefaultValue(null)]
        public List<object> SelectedItems 
        {   
            get { return _selecteditems; }
            set
            {
                _selecteditems = value;
                ReRender();
            }
        }

        // Flag to enable or disable rendering the grid
        /// <summary>
        /// Gets or sets a value indicating whether rendering is suspended.
        /// </summary>
        /// <remarks>
        /// When <c>true</c>, rendering is suspended and no further rendering will be performed until <see cref="SuspendRendering"/> is set to <c>false</c>.
        /// </remarks>
        /// <value>
        /// <c>true</c> if rendering is suspended; otherwise, <c>false</c>.
        /// </value>
        [DefaultValue(false)]
        public bool SuspendRendering
        {
            get { return _suspendRendering; }
            set
            {
                _suspendRendering = value;
                ReRender();
            }
        }

        // Flag to enable or disable autosizing the cells to the contents
        /// <summary>
        /// Gets or sets a value indicating whether the cells in the property will automatically adjust their size to fit their contents.
        /// </summary>
        /// <remarks>
        /// The default value is true.
        /// When set to true, the cells in the property will automatically adjust their size to fit the content within them.
        /// When set to false, the cells will not resize automatically and the content might be truncated if it does not fit within the cell boundaries.
        /// </remarks>
        [DefaultValue(true)]
        public bool AutosizeCellsToContents
        {
            get { return _autosizeCellsToContents; }
            set
            {
                _autosizeCellsToContents = value;
                ReRender();
            }
        }

        // The width of the grid in Pixels
        /// <summary>
        /// Gets or sets the width of the grid.
        /// </summary>
        /// <value>
        /// The width of the grid.
        /// </value>
        /// <remarks>
        /// The default value is 800.
        /// </remarks>
        [DefaultValue(800)]
        public int GridWidth
        {
            get { return _gridWidth; }
            set
            {
                _gridWidth = value;
                ReRender();
            }
        }

        // The height of the grid in Pixels
        /// <summary>
        /// Gets or sets the height of the grid.
        /// </summary>
        /// <value>
        /// The height of the grid.
        /// </value>
        [DefaultValue(300)]
        public int GridHeight
        {
            get { return _gridHeight; }
            set
            {
                _gridHeight = value;
                ReRender();
            }
        }

        // Boolean to Show or Hide Crosshairs on hovering over a cell
        /// <summary>
        /// Gets or sets a value indicating whether the crosshairs are shown.
        /// </summary>
        /// <value>
        /// <c>true</c> if the crosshairs are shown; otherwise, <c>false</c>.
        /// </
        [DefaultValue(true)]
        public bool ShowCrossHairs
        {
            get { return _showCrossHairs; }
            set
            {
                _showCrossHairs = value;
                ReRender();
            }
        }

        // Boolean to Show or Hide A set of self contained test objects in the grid
        /// <summary>
        /// Gets or sets a value indicating whether the property should be populated with test data.
        /// </summary>
        /// <remarks>
        /// When set to <c>true</c>, the property will be populated with test data.
        /// When set to <c>false</c>, the property will be cleared.
        /// </remarks>
        [DefaultValue(false)]
        public bool PopulateWithTestData
        {
            get { return _populateWithTestData; }
            set
            {
                _populateWithTestData = value;

                if (_populateWithTestData)
                {
                    PopulateTestData();

                }
                else
                {
                    Items.Clear();
                }

                ReRender();
            }
        }

        // An accelerator for Mouse Wheel scrolling Operations
        /// <summary>
        /// The scroll multiplier property controls how much the scroll wheel increments or decrements the value.
        /// A higher value will result in a faster scroll movement, while a lower value will result in a slower scroll movement.
        /// </summary>
        /// <value>
        /// The default value for ScrollMultiplier is 3.
        /// </value>
        /// <remarks>
        /// Changing the ScrollMultiplier value will trigger a re-render of the component.
        /// </remarks>
        [DefaultValue(3)]
        public int ScrollMultiplier
        {
            get { return _scrollMultiplier; }
            set
            {
                _scrollMultiplier = value;
                ReRender();
            }
        }

        // The current row under the mouse
        /// <summary>Gets or sets the current mouse row position.</summary>
        /// <value>The current mouse row position.</value>
        /// <remarks>
        /// The mouse row position refers to the row index of the mouse pointer within a grid or table.
        /// By default, the value is set to 0.
        /// </remarks>
        [DefaultValue(0)]
        public int CurMouseRow
        {
            get { return _curMouseRow; }
            set
            {
                _curMouseRow = value;
                //this.ReRender();
            }
        }

        // The current column under the mouse   
        /// <summary>
        /// Gets or sets the current mouse column.
        /// </summary>
        /// <remarks>
        /// This property represents the column index of the mouse cursor position.
        /// </remarks>
        /// <value>
        /// The current mouse column.
        /// </value>
        [DefaultValue(0)]
        public int CurMouseCol
        {
            get { return _curMouseCol; }
            set
            {
                _curMouseCol = value;
                //this.ReRender();
            }
        }

        // list of columns that will need to be right justified
        /// <summary>
        /// Gets or sets the list of columns to justify. </summary> <value>
        /// The list of columns to justify. </value> <remarks>
        /// When setting the value of this property, it triggers the ReRender method to update the rendering of the control. </remarks> <seealso cref="ReRender"/> <seealso cref="DefaultValueAttribute"/>
        /// /
        [DefaultValue(null)]
        public HashSet<string> JustifyColumns
        {
            get { return _justifyColumns; }
            set
            {
                _justifyColumns = value;
                ReRender();
            }
        }

        // list of columns that will need to be truncated at truncatecolumnlength
        /// <summary>
        /// Gets or sets the list of columns that should be truncated.
        /// </summary>
        /// <value>
        /// The list of columns that should be truncated.
        /// </value>
        /// <remarks>
        /// This property is used to specify the columns that should have their contents truncated.
        /// Truncation means that the contents of the columns will be cut off after a certain number of characters.
        /// When setting this property, the <see cref="ReRender"/> method is called to update the rendering of the control.
        /// The default value is null.
        /// </remarks>
        [DefaultValue(null)]
        public HashSet<string> TruncateColumns
        {
            get { return _truncateColumns; }
            set
            {
                _truncateColumns = value;
                ReRender();
            }
        }

        // The number of characters that columns that are being truncated
        // will be truncated at
        /// <summary>
        /// Gets or sets the length at which a column should be truncated.
        /// </summary>
        /// <remarks>
        /// The default value for this property is 30. Setting this property will automatically trigger a re-rendering of the column.
        /// </remarks>
        /// <value>
        /// The length at which a column should be truncated.
        /// </value>
        [DefaultValue(30)]
        public int TruncateColumnLength
        {
            get { return _truncateColumnLength; }
            set
            {
                _truncateColumnLength = value;
                ReRender();
            }
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// The ReRender() method is responsible for redrawing the entire grid component on the UI.
        /// It engages only when a canvas is available and rendering is not suspended.
        /// The rendering process starts by clearing existing elements from the canvas. Next, it handles
        /// grid title rendering if a title is provided. The rendered title will vary in dimensions and
        /// styles based on the necessary grid properties.
        /// The method then computes the width and height for each cell in the grid, and can autosize the
        /// cells based on the AutosizeCellsToContents property. The grid header row is then rendered with
        /// each header stylized according to specific properties.
        /// After this, the method proceeds to render the data rows of the grid. Depending on states like
        /// selected or highlighted, different styles or colors may be applied to the row cells.
        /// The method also handles possible triggering of GridHover event when the mouse pointer has moved
        /// to a different grid cell.
        /// Throughout this entire process, any exceptions thrown during rendering are caught and
        /// suppressed, preventing the UI from crashing due to rendering issues. These exceptions are
        /// logged for debugging purposes.
        /// </summary>
        /// <summary>Maps a directory-compare state to the row background brush used while marked.
        /// Brushes come from theme tokens (resolved in <see cref="ApplyTheme"/>) so they adapt to Light/Dark.</summary>
        private IBrush CompareBrush(RowCompareState state) => state switch
        {
            RowCompareState.Unique       => _compareUnique,
            RowCompareState.Newer        => _compareNewer,
            RowCompareState.Older        => _compareOlder,
            RowCompareState.Different    => _compareDifferent,
            RowCompareState.Inaccessible => _compareInaccessible,
            _                            => Brushes.Transparent,
        };

        #region Theming

        /// <summary>Resolves a theme resource brush by key for this control's current variant,
        /// falling back to <paramref name="fallback"/> if the resource isn't available yet.</summary>
        private IBrush ResolveBrush(string key, IBrush fallback)
        {
            if (this.TryFindResource(key, this.ActualThemeVariant, out var val) && val is IBrush b)
                return b;
            return fallback;
        }

        /// <summary>
        /// Pulls every grid brush from the app's semantic theme tokens for the current Light/Dark
        /// variant and repaints. Called when the control attaches and whenever the theme changes,
        /// so the Canvas-painted grid tracks the theme like the rest of the app.
        /// </summary>
        private void ApplyTheme()
        {
            _gridBackground        = ResolveBrush("GridBackgroundBrush",      Brushes.Cornsilk);
            _gridCellBrush         = ResolveBrush("GridCellBrush",            Brushes.Wheat);
            _gridCellContentBrush  = ResolveBrush("GridCellTextBrush",        Brushes.Black);
            _gridCellHighlightContentBrush = ResolveBrush("GridCellTextBrush", Brushes.Black);
            _gridCellOutline       = ResolveBrush("GridCellOutlineBrush",     Brushes.Black);
            _gridHeaderBackground  = ResolveBrush("GridHeaderBackgroundBrush", Brushes.Cyan);
            _gridHeaderBrush       = ResolveBrush("GridHeaderTextBrush",      Brushes.DarkBlue);
            _gridTitleBackground   = ResolveBrush("GridTitleBackgroundBrush", Brushes.Blue);
            _gridTitleBrush        = ResolveBrush("GridTitleTextBrush",       Brushes.White);

            _gridSelectedItemBrush = ResolveBrush("RowSelectedBrush",         Brushes.AliceBlue);
            _gridCellHighlightBrush = ResolveBrush("RowHoverBrush",           Brushes.LightBlue);
            _gridCursorBrush       = ResolveBrush("RowCursorBrush",           Brushes.DodgerBlue);
            _gridDropTargetBrush   = ResolveBrush("DropTargetBrush",          Brushes.Gold);
            _activePanelBrush      = ResolveBrush("ActivePanelFrameBrush",    Brushes.DodgerBlue);

            _compareUnique         = ResolveBrush("CompareUniqueBrush",       Brushes.LightGreen);
            _compareNewer          = ResolveBrush("CompareNewerBrush",        Brushes.LightSkyBlue);
            _compareOlder          = ResolveBrush("CompareOlderBrush",        Brushes.Gainsboro);
            _compareDifferent      = ResolveBrush("CompareDifferentBrush",    Brushes.Khaki);
            _compareInaccessible   = ResolveBrush("CompareInaccessibleBrush", Brushes.LightCoral);

            if (TheCanvas != null) TheCanvas.Background = _gridBackground;

            ReRender();
        }

        /// <summary>
        /// Returns black or white — whichever is more legible over <paramref name="bg"/> — using the
        /// WCAG relative-luminance crossover (~0.179). This lets row text stay readable over ANY row
        /// background (normal, selection, hover, drop target, and every compare color) in both themes,
        /// without hand-tuning a text color per background.
        /// </summary>
        // Label tints, mixed into the grid's background so they stay soft in light and dark themes alike.
        private readonly Dictionary<(LabelColour, Color), IBrush> _labelBrushes = new();

        private IBrush LabelBrush(LabelColour colour)
        {
            Color bg = _gridCellBrush is ISolidColorBrush s ? s.Color : Colors.White;
            if (_labelBrushes.TryGetValue((colour, bg), out var brush)) return brush;
            Color c = colour switch
            {
                LabelColour.Red => Color.FromRgb(0xE5, 0x48, 0x4D),
                LabelColour.Orange => Color.FromRgb(0xF0, 0x8C, 0x2E),
                LabelColour.Yellow => Color.FromRgb(0xE8, 0xC5, 0x2A),
                LabelColour.Green => Color.FromRgb(0x46, 0xA7, 0x58),
                LabelColour.Blue => Color.FromRgb(0x3E, 0x7B, 0xE0),
                LabelColour.Purple => Color.FromRgb(0x9A, 0x5C, 0xD0),
                _ => Color.FromRgb(0x8E, 0x8E, 0x8E),
            };
            const double mix = 0.38;
            byte M(byte a, byte b) => (byte)Math.Round(a + (b - a) * mix);
            brush = new SolidColorBrush(Color.FromRgb(M(bg.R, c.R), M(bg.G, c.G), M(bg.B, c.B)));
            _labelBrushes[(colour, bg)] = brush;
            return brush;
        }

        private static IBrush ReadableTextFor(IBrush bg)
        {
            if (bg is ISolidColorBrush scb)
                return RelativeLuminance(scb.Color) > 0.179 ? Brushes.Black : Brushes.White;
            return Brushes.Black;
        }

        private static double RelativeLuminance(Color c)
        {
            double r = LinearizeChannel(c.R / 255.0);
            double g = LinearizeChannel(c.G / 255.0);
            double b = LinearizeChannel(c.B / 255.0);
            return 0.2126 * r + 0.7152 * g + 0.0722 * b;
        }

        private static double LinearizeChannel(double ch)
            => ch <= 0.03928 ? ch / 12.92 : Math.Pow((ch + 0.055) / 1.055, 2.4);

        #endregion

        /// <summary>Applies per-name compare states to the current rows and repaints.</summary>
        public void SetCompareStates(IReadOnlyDictionary<string, RowCompareState> states)
        {
            foreach (var obj in _items)
            {
                if (obj is AFileEntry af)
                    af.CompareState = states.TryGetValue(af.Name, out var s) ? s : RowCompareState.None;
            }
            ReRender();
        }

        /// <summary>Clears all compare marking and repaints.</summary>
        public void ClearCompareStates()
        {
            bool any = false;
            foreach (var obj in _items)
            {
                if (obj is AFileEntry af && af.CompareState != RowCompareState.None)
                {
                    af.CompareState = RowCompareState.None;
                    any = true;
                }
            }
            if (any) ReRender();
        }

        public void ReRender()
        {
            AnnounceCursorIfChanged();
            try
            {
                if (TheCanvas != null && !_suspendRendering)
                {
                    // the canvas exists so lets render the grid
                    _suspendRendering = true;

                    // Thumbnails view is a completely different (tiled) layout, so it takes its own
                    // self-contained render path rather than the property-per-column table below.
                    if (_viewMode == GridViewMode.Thumbnails)
                    {
                        try { RenderThumbnails(); } catch { /* match the list path's swallow */ }
                        _suspendRendering = false;
                        return;
                    }

                    // clear the canvas

                    BackingCanvas = new Canvas();
                    BackingCanvas.Width = TheCanvas.Width;
                    BackingCanvas.Height = TheCanvas.Height;
                    //TheCanvas.Children.Add(BackingCanvas);

                    BackingCanvas.Children.Clear();

                    _gridHeaderAndTitleHeight = 0;

                    #region Render Title

                    if (GridTitle != String.Empty)
                    {
                        var formattedText =
                            new FormattedText(GridTitle, CultureInfo.CurrentCulture,
                                FlowDirection.LeftToRight, GridTitleTypeface, GridTitleFontSize,
                                GridTitleBrush);

                        Rectangle rr = new Rectangle();
                        rr.Width = BackingCanvas.Width;
                        //rr.Height = formattedText.Height;

                        if (GridTitleHeight < formattedText.Height)
                        {
                            rr.Height = formattedText.Height;
                            _gridTitleHeight = (int)formattedText.Height;
                            _gridHeaderAndTitleHeight = _gridTitleHeight;
                        }
                        else
                            {
                                rr.Height = GridTitleHeight;

                                _gridTitleHeight = (int)formattedText.Height;

                                _gridHeaderAndTitleHeight = _gridTitleHeight;
                            }

                            //this.gridHeaderAndTitleHeight = this.gridTitleHeight;

                            rr.Fill = GridTitleBackground;
                            Canvas.SetLeft(rr, 0);
                            Canvas.SetTop(rr, 0);
                            BackingCanvas.Children.Add(rr);

                            TextBlock ttb = new TextBlock();
                            ttb.Text = GridTitle;
                            ttb.FontSize = GridTitleFontSize;
                            ttb.Foreground = GridTitleBrush;
                            ttb.FontFamily = GridTitleTypeface.FontFamily;
                            ttb.FontWeight = GridTitleTypeface.Weight;
                            ttb.FontStyle = GridTitleTypeface.Style;
                            Canvas.SetLeft(ttb, 0);
                            Canvas.SetTop(ttb, 0);
                            BackingCanvas.Children.Add(ttb);

                        }
                        else
                        {
                            // No title: collapse the title strip's height so the column-header row
                            // (which draws at _gridTitleHeight) sits at the very top of the panel and
                            // the reclaimed space goes to the file list. Without this, _gridTitleHeight
                            // keeps its stale value and leaves a blank gap above the headers.
                            _gridTitleHeight = 0;
                        }

                        #endregion

                        #region FigureOut Cell Sizes

                        _rowHeights = new int[_items.Count];
                        _gridRows = _items.Count;
                        int row = 0;

                        if (_items.Count > 0)
                        {
                            List<PropertyInfoModel> schema = GetObjectSchema(_items[0]);

                            _colWidths = new int[schema.Count];
                            _gridCols = schema.Count;
                            int idx = 0;
                            //int tempval = 0;

                            foreach (PropertyInfoModel property in schema)
                            {
                                var formattedText =
                                    new FormattedText(property.Name, CultureInfo.CurrentCulture,
                                        FlowDirection.LeftToRight,
                                        GridHeaderTypeface,
                                        GridHeaderFontSize,
                                        GridTitleBrush);

                                _colWidths[idx] = (int)formattedText.Width + 10;

                                idx++;
                            }



                            // we now have column widths, lets see if we need to autosize the cells

                            if (AutosizeCellsToContents)
                            {
                                // we need to autosize the cells

                                var rowidx = 0;

                                foreach (object item in _items)
                                {
                                    idx = 0;

                                    int tempval = 0;


                                    foreach (PropertyInfo property in VisibleProperties(item.GetType()))
                                    {
                                        //property.GetValue(item)

                                        string thestringtomeasure = property.GetValue(item)?.ToString() + "";

                                        if (_truncateColumns.Contains(property.Name))
                                        {
                                            if (thestringtomeasure.Length > _truncateColumnLength)
                                            {
                                                thestringtomeasure =
                                                    thestringtomeasure.Substring(0, _truncateColumnLength) + "...";
                                            }

                                        }

                                        var formattedText =
                                            new FormattedText(thestringtomeasure,
                                                CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                                                _gridTypeface, _gridFontSize,
                                                _gridCellBrush);
                                        if (_colWidths[idx] < formattedText.Width + 10)
                                        {
                                            _colWidths[idx] = (int)formattedText.Width + 10;
                                        }

                                        if ((int)formattedText.Height + 2 > tempval)
                                        {
                                            tempval = (int)formattedText.Height + 2;
                                        }

                                        idx++;
                                    }

                                    _rowHeights[rowidx] = tempval;
                                    tempval = 0;
                                    rowidx++;

                                }
                            }
                        }

                        UpdateHorizontalScrollRange();

                        #endregion

                        #region Render Grid Header

                        if (_items.Count > 0)
                        {
                            List<PropertyInfoModel> schema = GetObjectSchema(_items[0]);
                            int left = 0;
                            int top = _gridTitleHeight;
                            int tempheight = 0;


                            int idx = 0;

                            foreach (PropertyInfoModel property in schema)
                            {
                                var formattedText =
                                    new FormattedText(property.Name, CultureInfo.CurrentCulture,
                                        FlowDirection.LeftToRight,
                                        GridHeaderTypeface,
                                        GridHeaderFontSize,
                                        GridTitleBrush);

                                // see if the height of the text is greater than the current height
                                // gathered for the header physical height on the grid
                                if (tempheight == 0)
                                {
                                    tempheight = (int)formattedText.Height;
                                }
                                else
                                {
                                    if (tempheight < formattedText.Height)
                                    {
                                        tempheight = (int)formattedText.Height;
                                    }
                                }

                                Rectangle rr1 = new Rectangle();
                                rr1.Width = _colWidths[idx];

                                //this.colWidths[idx] = (int)rr1.Width;

                                rr1.Height = (int)formattedText.Height + 2;
                                rr1.Fill = GridHeaderBackground;
                                //rr1.StrokeThickness = 1;
                                Canvas.SetLeft(rr1, left - _gridXShift);
                                Canvas.SetTop(rr1, top);

                                BackingCanvas.Children.Add(rr1);

                                Rectangle rr = new Rectangle();
                                rr.Width = _colWidths[idx]; //(int)formattedText.Width + 10;
                                rr.Height = (int)formattedText.Height + 2;
                                rr.Stroke = _gridCellOutline;
                                rr.StrokeThickness = 1;
                                Canvas.SetLeft(rr, left - _gridXShift);
                                Canvas.SetTop(rr, top);

                                BackingCanvas.Children.Add(rr);

                                TextBlock ttb = new TextBlock();
                                ttb.Text = property.Name;
                                ttb.FontSize = GridHeaderFontSize;
                                ttb.Foreground = GridHeaderBrush;
                                ttb.FontFamily = GridHeaderTypeface.FontFamily;
                                ttb.FontWeight = GridHeaderTypeface.Weight;
                                ttb.FontStyle = GridHeaderTypeface.Style;
                                Canvas.SetLeft(ttb, left + 2 - _gridXShift);
                                Canvas.SetTop(ttb, top + 1);
                                BackingCanvas.Children.Add(ttb);

                                // Sort indicator (▲/▼) in the active sort column's header, right-aligned.
                                if (property.Name == SortColumnName)
                                {
                                    TextBlock ind = new TextBlock();
                                    ind.Text = SortAscending ? "▲" : "▼";
                                    ind.FontSize = GridHeaderFontSize;
                                    ind.Foreground = GridHeaderBrush;
                                    Canvas.SetLeft(ind, left + _colWidths[idx] - 12 - _gridXShift);
                                    Canvas.SetTop(ind, top + 1);
                                    BackingCanvas.Children.Add(ind);
                                }

                                left += _colWidths[idx];

                                idx++;
                            }

                            _gridHeaderAndTitleHeight += tempheight;
                        }

                        #endregion

                        // coming out of here we should have our grids Title and Header Row rendered
                        // we should also know at what Y coordinate to start rendering the data rows
                        // as it will be the gridHeaderAndTitleHeight

                        #region Render Grid Data Rows

                        if (_items.Count > 0)
                        {
                            int left = 0;
                            int top = _gridHeaderAndTitleHeight;

                            int idx = 0;
                            int rowidx = 0;

                            foreach (object item in _items)
                            {

                                IBrush tbb = _gridCellBrush;

                                if (item is AFileEntry cmpEntry && cmpEntry.CompareState != RowCompareState.None)
                                {
                                    tbb = CompareBrush(cmpEntry.CompareState);
                                }
                                else if (item is AFileEntry labelled && labelled.LabelColour != LabelColour.None)
                                {
                                    tbb = LabelBrush(labelled.LabelColour);
                                }

                                if (_selecteditems.Contains(item))
                                {
                                    tbb = _gridSelectedItemBrush;
                                }

                                if (rowidx == TheItemUnderTheMouse.rowID && _mouseInControl)
                                {
                                    tbb = _gridCellHighlightBrush;
                                }

                                // During a drag, the hovered destination folder wins visually.
                                if (ReferenceEquals(item, _dropHighlightItem))
                                {
                                    tbb = _gridDropTargetBrush;
                                }

                                // Choose the row text color for legibility over whatever background won
                                // (normal, compare, selection, hover, or drop target) in either theme.
                                IBrush tcb = ReadableTextFor(tbb);

                                idx = 0;
                                left = 0;

                                if (rowidx < _gridYShift)
                                {
                                    rowidx++;
                                }
                                else
                                {
                                    string lastCellItemText = "";
                                    foreach (PropertyInfo property in VisibleProperties(item.GetType()))
                                    {
                                        //property.GetValue(item)

                                        var formattedText =
                                            new FormattedText(property.GetValue(item)?.ToString() + "",
                                                CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                                                _gridTypeface, _gridFontSize,
                                                _gridCellBrush);

                                        Rectangle rr = new Rectangle();
                                        rr.Width = _colWidths[idx];
                                        rr.Height = _rowHeights[rowidx];

                                        rr.Fill = tbb;

                                        // Do our Grid Clipping Here
                                        if ((left - _gridXShift + rr.Width > 0) &&
                                            (top <= TheCanvas.Height) &&
                                            (left - _gridXShift <= TheCanvas.Width))
                                        {

                                            Canvas.SetLeft(rr, left - _gridXShift);
                                            Canvas.SetTop(rr, top);

                                            BackingCanvas.Children.Add(rr);


                                            Rectangle rr1 = new Rectangle();
                                            rr1.Width = _colWidths[idx];
                                            rr1.Height = _rowHeights[rowidx];
                                            // The keyboard-cursor row gets a thicker accent outline so it
                                            // reads as "focused" even when it is also selected or hovered.
                                            if (rowidx == _cursorIndex)
                                            {
                                                rr1.Stroke = _gridCursorBrush;
                                                rr1.StrokeThickness = 2;
                                            }
                                            else
                                            {
                                                rr1.Stroke = _gridCellOutline;
                                                rr1.StrokeThickness = 1;
                                            }
                                            Canvas.SetLeft(rr1, left - _gridXShift);
                                            Canvas.SetTop(rr1, top);

                                            BackingCanvas.Children.Add(rr1);

                                            string theText = (property.GetValue(item)?.ToString() + "").ToUpper()
                                                .Trim();

                                            if (theText == "TRUE" ||
                                                theText == "FALSE" ||
                                                theText == "YES" ||
                                                theText == "NO")
                                            {
                                                // Create an image control.
                                                var image = new Image();

                                                if (theText == "TRUE" || theText == "YES")
                                                {
                                                    image.Source = _folder;
                                                    image.Width = _rowHeights[rowidx] - 2;
                                                    image.Height = _rowHeights[rowidx] - 2;
                                                }
                                                else
                                                {
                                                    image.Source = _file;
                                                    image.Width = _rowHeights[rowidx] - 2;
                                                    image.Height = _rowHeights[rowidx] - 2;
                                                }

                                                // Set the position of the image on the canvas.

                                                var leftoffset = (_colWidths[idx] - _rowHeights[rowidx]) / 2;
                                                Canvas.SetLeft(image, left + leftoffset - _gridXShift);
                                                Canvas.SetTop(image, top + 1);

                                                // Add the image to the canvas.
                                                BackingCanvas.Children.Add(image);
                                            }
                                            else
                                            {

                                                TextBlock ttb = new TextBlock();
                                                //ttb.Text = property.GetValue(item)?.ToString() + "";
                                                ttb.FontSize = _gridFontSize;
                                                ttb.Foreground = tcb;
                                                ttb.FontFamily = _gridTypeface.FontFamily;
                                                ttb.FontWeight = _gridTypeface.Weight;
                                                ttb.FontStyle = _gridTypeface.Style;

                                                // Here we look for idx in JustifyColumns
                                                // if its there we might pad the strings placement
                                                // to the right to give it a right justification

                                                int leftoffset = 2;

                                                string thestringtoprint = property.GetValue(item)?.ToString() + "";

                                                if (_truncateColumns.Contains(property.Name))
                                                {
                                                    // here we need to truncate the string being rendered
                                                    if (thestringtoprint.Length > _truncateColumnLength)
                                                    {
                                                        thestringtoprint =
                                                            thestringtoprint.Substring(0, _truncateColumnLength) +
                                                            "...";
                                                    }

                                                }

                                                ttb.Text = thestringtoprint;

                                                if (JustifyColumns.Contains(property.Name))
                                                {
                                                    var theTextFormatted =
                                                        new FormattedText(thestringtoprint,
                                                            CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                                                            _gridTypeface, _gridFontSize,
                                                            _gridCellBrush);

                                                    leftoffset = _colWidths[idx] - (int)theTextFormatted.Width - 2;
                                                }


                                                Canvas.SetLeft(ttb, left + leftoffset - _gridXShift);
                                                Canvas.SetTop(ttb, top + 1);
                                                BackingCanvas.Children.Add(ttb);
                                                lastCellItemText = ttb.Text;
                                            }
                                        }

                                        left += _colWidths[idx];

                                        idx++;
                                    }

                                    top += _rowHeights[rowidx];
                                    rowidx++;
                                }

                            }
                        }

                        #endregion

                        // Setup the Verticle Scrollbar
                        // Here we will only scroll whole rows by the setting
                        // the max value of the scrollbar to be the number of rows total in the grid

                        TheVerticleScrollBar.Minimum = 0;
                        TheVerticleScrollBar.Maximum = _items.Count;
                        TheVerticleScrollBar.ViewportSize = 10;   // list default (may have been changed by Thumbnails view)
                        TheHorizontalScrollBar.IsVisible = true;  // list view can scroll wide columns

                        //if (this.showCrossHairs)
                        //{
                        //    RenderCrossHairs();
                        //}

                        // Figure out the ROW we are on

                        //RecalcItemUnderMouse();
                        
                        if (TheItemUnderTheMouseLast.rowID != TheItemUnderTheMouse.rowID)
                        {
                            //TheItemUnderTheMouseLast = TheItemUnderTheMouse;
                            GridHover?.Invoke(this, TheItemUnderTheMouse);
                        }

                        //GridHover?.Invoke(this, TheItemUnderTheMouse);

                       // Active-panel frame: a thin accent border around the canvas edge so the user
                       // can see at a glance which panel the keyboard is driving.
                       if (_isActivePanel)
                       {
                           double frameW = CanvasWidth();
                           double frameH = CanvasHeight();
                           Rectangle frame = new Rectangle();
                           frame.Width = frameW - 2;
                           frame.Height = frameH - 2;
                           frame.Stroke = _activePanelBrush;
                           frame.StrokeThickness = 2;
                           frame.Fill = null;
                           Canvas.SetLeft(frame, 1);
                           Canvas.SetTop(frame, 1);
                           BackingCanvas.Children.Add(frame);
                       }

                       // Floating Copy/Move badge overlay (drawn last so it sits on top of the rows).
                       DrawDragIndicator();

                       // here we blit TheBackingCanvas onto TheCanvas
                       TheCanvas.Children.Clear();
                       TheCanvas.Children.Add(BackingCanvas);

                       BackingCanvas = null;
                        

                    _suspendRendering = false;
                }
                

            }
            catch (Exception)
            {
                // Rendering is best-effort; a failure here must not tear down the grid.
            }
        }

        /// <summary>
        /// Renders the panel as a wrapped grid of thumbnail tiles (image/icon over a filename label).
        /// Self-contained: builds its own backing canvas and blits it, mirroring <see cref="ReRender"/>'s
        /// title strip, active-panel frame and drag badge. Only the tile rows that fall inside the
        /// viewport are built (windowed), so large folders stay cheap. In this mode <c>_gridYShift</c>
        /// is the first visible TILE ROW index (not an item index).
        /// </summary>
        private void RenderThumbnails()
        {
            BackingCanvas = new Canvas
            {
                Width = TheCanvas.Width,
                Height = TheCanvas.Height
            };

            double canvasW = CanvasWidth();
            double canvasH = CanvasHeight();

            // --- Title strip (no column header in thumbnails view) ---
            _gridHeaderAndTitleHeight = 0;
            if (GridTitle != String.Empty)
            {
                var ft = new FormattedText(GridTitle, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                    GridTitleTypeface, GridTitleFontSize, GridTitleBrush);

                int stripH = GridTitleHeight < ft.Height ? (int)ft.Height : GridTitleHeight;
                _gridTitleHeight = (int)ft.Height;

                var bar = new Rectangle { Width = BackingCanvas.Width, Height = stripH, Fill = GridTitleBackground };
                Canvas.SetLeft(bar, 0); Canvas.SetTop(bar, 0);
                BackingCanvas.Children.Add(bar);

                var ttl = new TextBlock
                {
                    Text = GridTitle, FontSize = GridTitleFontSize, Foreground = GridTitleBrush,
                    FontFamily = GridTitleTypeface.FontFamily, FontWeight = GridTitleTypeface.Weight,
                    FontStyle = GridTitleTypeface.Style
                };
                Canvas.SetLeft(ttl, 0); Canvas.SetTop(ttl, 0);
                BackingCanvas.Children.Add(ttl);

                _gridHeaderAndTitleHeight = _gridTitleHeight;
            }
            else
            {
                _gridTitleHeight = 0;
            }

            // --- Tile metrics ---
            int img = ThumbnailSize;
            const int pad = 8;
            int labelH = (int)Math.Ceiling((_gridFontSize + 4) * 2.0);   // two lines of filename
            _thumbTileW = img + pad * 2;
            _thumbTileH = img + 4 + labelH + pad;

            int usableW = (int)canvasW;
            int cols = Math.Max(1, usableW / _thumbTileW);
            _thumbCols = cols;

            int count = _items.Count;
            _thumbRows = count == 0 ? 0 : (count + cols - 1) / cols;

            double tileAreaH = canvasH - _gridHeaderAndTitleHeight;
            _thumbVisibleRows = Math.Max(1, (int)(tileAreaH / _thumbTileH));

            int maxFirstRow = Math.Max(0, _thumbRows - _thumbVisibleRows);

            // Vertical scrollbar counts tile ROWS. Setting ViewportSize = visible rows sizes the thumb
            // correctly and gives it real travel (without it the thumb nearly fills the short track and
            // dragging feels dead). Tiles wrap to the width, so there is no horizontal scroll here.
            TheVerticleScrollBar.Minimum = 0;
            TheVerticleScrollBar.Maximum = maxFirstRow;
            TheVerticleScrollBar.ViewportSize = _thumbVisibleRows;
            TheVerticleScrollBar.SmallChange = 1;
            TheVerticleScrollBar.LargeChange = Math.Max(1, _thumbVisibleRows);

            // Clamp only when actually out of range (folder change / resize / over-scroll). Do NOT write
            // Value back on every render: during a thumb drag the scrollbar owns its (fractional) Value,
            // and the Scroll handler floors it into _gridYShift — writing that floored int back each event
            // would reset the drag baseline and make the thumb snap to the top. A stale Value is coerced
            // into range by setting Maximum above.
            if (_gridYShift > maxFirstRow)
            {
                _gridYShift = maxFirstRow;
                TheVerticleScrollBar.Value = _gridYShift;
            }
            if (_gridYShift < 0) _gridYShift = 0;

            TheHorizontalScrollBar.IsVisible = false;
            _gridXShift = 0;

            // Center the tile grid within the usable width.
            int gridW = cols * _thumbTileW;
            int xOffset = Math.Max(0, (usableW - gridW) / 2);

            // Windowed: only rows in [firstRow, lastRow] (one extra for a partially visible bottom row).
            int firstRow = _gridYShift;
            int lastRow = Math.Min(_thumbRows - 1, firstRow + _thumbVisibleRows);

            for (int r = firstRow; r <= lastRow && r >= 0; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int idx = r * cols + c;
                    if (idx >= count) break;

                    object item = _items[idx];
                    var entry = item as AFileEntry;

                    int tileX = xOffset + c * _thumbTileW;
                    int tileY = _gridHeaderAndTitleHeight + (r - firstRow) * _thumbTileH;

                    // Background state (same precedence as the list: compare < selection < hover < drop).
                    IBrush? bg = null;
                    if (entry != null && entry.CompareState != RowCompareState.None)
                        bg = CompareBrush(entry.CompareState);
                    else if (entry != null && entry.LabelColour != LabelColour.None)
                        bg = LabelBrush(entry.LabelColour);
                    if (_selecteditems.Contains(item))
                        bg = _gridSelectedItemBrush;
                    if (idx == TheItemUnderTheMouse.rowID && _mouseInControl)
                        bg = _gridCellHighlightBrush;
                    if (ReferenceEquals(item, _dropHighlightItem))
                        bg = _gridDropTargetBrush;

                    // Tile plate: drawn when the tile has a state background or holds the keyboard cursor.
                    if (bg != null || idx == _cursorIndex)
                    {
                        var plate = new Rectangle
                        {
                            Width = _thumbTileW - 4, Height = _thumbTileH - 4,
                            RadiusX = 6, RadiusY = 6,
                            Fill = bg
                        };
                        if (idx == _cursorIndex) { plate.Stroke = _gridCursorBrush; plate.StrokeThickness = 2; }
                        Canvas.SetLeft(plate, tileX + 2); Canvas.SetTop(plate, tileY + 2);
                        BackingCanvas.Children.Add(plate);
                    }

                    // Image: the generated thumbnail if present, otherwise a generic folder/file icon.
                    IImage src = entry?.Thumbnail;
                    if (src == null) src = (entry != null && entry.Typ) ? _folder : _file;

                    var image = new Image { Source = src, Width = img, Height = img, Stretch = Stretch.Uniform };
                    Canvas.SetLeft(image, tileX + (_thumbTileW - img) / 2);
                    Canvas.SetTop(image, tileY + pad / 2 + 2);
                    BackingCanvas.Children.Add(image);

                    // Filename label (centered, wraps to two lines then ellipsizes).
                    IBrush textBrush = ReadableTextFor(bg ?? _gridBackground);
                    var label = new TextBlock
                    {
                        Text = entry?.Name ?? (item?.ToString() ?? ""),
                        FontSize = _gridFontSize,
                        Foreground = textBrush,
                        FontFamily = _gridTypeface.FontFamily,
                        FontWeight = _gridTypeface.Weight,
                        FontStyle = _gridTypeface.Style,
                        Width = _thumbTileW - 6,
                        TextAlignment = TextAlignment.Center,
                        TextWrapping = TextWrapping.Wrap,
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        MaxHeight = labelH + 2,
                        ClipToBounds = true
                    };
                    Canvas.SetLeft(label, tileX + 3);
                    Canvas.SetTop(label, tileY + pad / 2 + 2 + img + 2);
                    BackingCanvas.Children.Add(label);
                }
            }

            // Hover event parity with the list path.
            if (TheItemUnderTheMouseLast.rowID != TheItemUnderTheMouse.rowID)
                GridHover?.Invoke(this, TheItemUnderTheMouse);

            // Active-panel frame.
            if (_isActivePanel)
            {
                double frameW = CanvasWidth();
                double frameH = CanvasHeight();
                var frame = new Rectangle
                {
                    Width = frameW - 2, Height = frameH - 2,
                    Stroke = _activePanelBrush, StrokeThickness = 2, Fill = null
                };
                Canvas.SetLeft(frame, 1); Canvas.SetTop(frame, 1);
                BackingCanvas.Children.Add(frame);
            }

            DrawDragIndicator();

            TheCanvas.Children.Clear();
            TheCanvas.Children.Add(BackingCanvas);
            BackingCanvas = null;
        }

        /// <summary>
        /// Function name: RecalcItemUnderMouse
        /// Purpose: To calculate and store information about the item (or grid cell contents)
        /// that the mouse is currently hovering over.
        /// Initialize row and column index to -1
        /// These will hold the indices of the cell the mouse is over
        /// Initialize a variable "offsety" to accumulate the height or width as we go through
        /// the rows or columns
        /// Iterate over each row starting from _gridYShift to total _gridRows
        /// Update y-axis offset by adding the height of current row.
        /// If the current mouse Y position minus the grid header and title height is less
        /// than this offset, the mouse is in the current row
        /// Record row index and break loop
        /// If not, set row index back to -1 to signify that mouse is not over a row
        /// Now reset y-axis offset to 0 again for processing columns
        /// Iterate over each column from 0 to total _gridCols
        /// Update y-axis offset by adding the width of the current column.
        /// If the current mouse X position plus _gridXShift is less than this offset, the mouse
        /// is in the current col
        /// Record column index and break loop.
        /// If not, set column index back to -1 to signify that mouse is not over a column
        /// After both the loops, check if mouse is over a cell in the grid ( both row and column
        /// indices are not -1 )
        /// Then set the rowID, colID, and ItemUnderMouse in TheItemUnderTheMouse object
        /// Initialize cellContent as an empty string
        /// If there are items
        /// Loop through properties of the item under the mouse
        /// If we've hit the index (idx) of TheItemUnderTheMouse.colID, set cellContent to the
        /// value of current property for the item in the hovered cell
        /// If mouse is not over any cell ( both row and column indices are -1 )
        /// Then set all properties in TheItemUnderTheMouse object to default values
        /// Note: This method is meant to be called every time the mouse moves to a
        /// new cell in the grid. The information it stores is then used to provide
        /// context for other operations (like displaying a tooltip with the cell's
        /// contents).
        /// </summary>
        private void RecalcItemUnderMouse()
        {
            // Thumbnails view: map the pointer to a tile (col, visible-row) → item index.
            if (_viewMode == GridViewMode.Thumbnails)
            {
                RecalcTileUnderMouse();
                return;
            }

            int rowidx = -1;
            int colidx = -1;

            int offsety = 0;

            for (int i = _gridYShift; i < _gridRows; i++)
            {
                offsety += _rowHeights[i];

                if (_curMouseY - _gridHeaderAndTitleHeight < offsety && _curMouseY != -1)
                {
                    rowidx = i;
                    break;
                }
                else
                {
                    rowidx = -1;
                }
            }

            offsety = 0;

            for (int i = 0; i < _gridCols; i++)
            {
                offsety += _colWidths[i];

                if (_curMouseX + _gridXShift < offsety)
                {
                    colidx = i;
                    break;
                }
                else
                {
                    colidx = -1;
                }
            }

            //GridHoverItem temp = TheItemUnderTheMouse;

            //Console.WriteLine("X: " + colidx + " Y: " + rowidx);

            if (rowidx > -1 && colidx > -1)
            {
                // we are actually over something so lets hydrate the something

                TheItemUnderTheMouse.rowID = rowidx;
                TheItemUnderTheMouse.colID = colidx;
                TheItemUnderTheMouse.ItemUnderMouse = _items[rowidx];

                TheItemUnderTheMouse.cellContent = "";

                if (Items.Count > 0)
                {
                    object theitem = TheItemUnderTheMouse.ItemUnderMouse; //this.items[this.TheItemUnderTheMouse.rowID];
                    int idx = 0;
                    foreach (PropertyInfo property in VisibleProperties(Items[0].GetType()))
                    {
                        if (idx == TheItemUnderTheMouse.colID)
                        {
                            TheItemUnderTheMouse.cellContent =
                                property.GetValue(Items[TheItemUnderTheMouse.rowID])?.ToString() + "";
                            break;
                        }

                        idx++;
                    }
                }
            }
            else
            {
                TheItemUnderTheMouse.rowID = -1;
                TheItemUnderTheMouse.colID = -1;
                TheItemUnderTheMouse.ItemUnderMouse = null;
                TheItemUnderTheMouse.cellContent = "";
            }
            
            
            /*
            for (int i = _gridYShift; i < _gridRows; i++)
            {
                offsety += _rowHeights[i];

                if (_curMouseY - _gridHeaderAndTitleHeight < offsety && _curMouseY != -1)
                {
                    TheItemUnderTheMouse.rowID = i;
                    break;
                }
            }

            // Figure out the COLUMN we are on

            offsety = 0;
            for (int i = 0; i < _gridCols; i++)
            {
                offsety += _colWidths[i];

                if (_lastPosition.X + _gridXShift < offsety)
                {
                    TheItemUnderTheMouse.colID = i;
                    if (_items.Count > 0)
                        TheItemUnderTheMouse.ItemUnderMouse = _items[TheItemUnderTheMouse.rowID];
                    break;
                }
            }

            // figure out the value of whats being hovered over
            TheItemUnderTheMouse.cellContent = "";

            if (Items.Count > 0)
            {
                object theitem = TheItemUnderTheMouse.ItemUnderMouse; //this.items[this.TheItemUnderTheMouse.rowID];
                int idx = 0;
                foreach (PropertyInfo property in VisibleProperties(Items[0].GetType()))
                {
                    if (idx == TheItemUnderTheMouse.colID)
                    {
                        TheItemUnderTheMouse.cellContent =
                            property.GetValue(Items[TheItemUnderTheMouse.rowID])?.ToString() + "";
                        break;
                    }

                    idx++;
                }
            }*/
        }

        /// <summary>
        /// Thumbnails-view hit test: maps the current mouse position to a tile and stores the item
        /// under it in <see cref="TheItemUnderTheMouse"/> (rowID = item index, colID = 0), or clears it
        /// when the pointer is over empty space. Uses the layout metrics computed by RenderThumbnails.
        /// </summary>
        private void RecalcTileUnderMouse()
        {
            int y = _curMouseY - _gridHeaderAndTitleHeight;
            int x = _curMouseX;

            int found = -1;
            if (_curMouseY != -1 && y >= 0 && x >= 0 && _thumbTileW > 0 && _thumbTileH > 0 && _thumbCols > 0)
            {
                int gridW = _thumbCols * _thumbTileW;
                int usableW = (int)(CanvasWidth());
                int xOffset = Math.Max(0, (usableW - gridW) / 2);

                int col = (x - xOffset) / _thumbTileW;
                int visRow = y / _thumbTileH;

                if (col >= 0 && col < _thumbCols && x >= xOffset)
                {
                    int idx = (_gridYShift + visRow) * _thumbCols + col;
                    if (idx >= 0 && idx < _items.Count) found = idx;
                }
            }

            if (found >= 0)
            {
                TheItemUnderTheMouse.rowID = found;
                TheItemUnderTheMouse.colID = 0;
                TheItemUnderTheMouse.ItemUnderMouse = _items[found];
                TheItemUnderTheMouse.cellContent = (_items[found] as AFileEntry)?.Name ?? "";
            }
            else
            {
                TheItemUnderTheMouse.rowID = -1;
                TheItemUnderTheMouse.colID = -1;
                TheItemUnderTheMouse.ItemUnderMouse = null;
                TheItemUnderTheMouse.cellContent = "";
            }
        }

        /// <summary>
        /// This method is used to test the PopulateTestData method.
        /// </summary>
        public void TestPopulate()
        {
            PopulateTestData();
        }

        /// <summary>
        /// Clears the children of TheCanvas, clears the _items collection, and triggers a re-render of the canvas.
        /// </summary>
        public void ClearTestPopulate()
        {
            TheCanvas.Children.Clear();
            _items.Clear();
            ReRender();
        }

        /// <summary>
        /// SetGridSize method sets the width and height of the canvas and the control itself based on the specified width and height values.
        /// </summary>
        /// <param name="width">The desired width of the canvas</param>
        /// <param name="height">The desired height of the canvas</param>
        public void SetGridSize(int width, int height)
        {
            TheCanvas.Width = width;
            TheCanvas.Height = height;
            Width = width + 12;
            Height = height + 12;
            ReRender();
        }

        /// <summary>
        /// Retrieves the name of the first selected folder from a grid containing AFILEENTRY objects.
        /// If no folder is selected, an empty string is returned.
        /// </summary>
        /// <returns>The name of the first selected folder, or an empty string if no folder is selected.</returns>
        public string GetFirstSelectedFolder()
        {
            string result = "";

            foreach (AFileEntry item in SelectedItems)
            {
                //var item = i.ItemUnderMouse as AFileEntry;

                if (item.Typ)
                {
                    result = item.Name;
                    break;
                }
            }

            return result;
        }

        /// <summary>
        /// Will enumerate the selected items and return a list of each selected items
        /// that is a file object. If no files are selected will return an empty list
        /// </summary>
        /// <returns>A list of file objects</returns>
        public List<AFileEntry> GetListOfSelectedFiles()
        {
            List<AFileEntry> result = new List<AFileEntry>();

            foreach (AFileEntry item in SelectedItems)
            {
                //var item = i.ItemUnderMouse as AFileEntry;

                if (!item.Typ)
                {
                    result.Add(item);
                }
            }

            return result;
        }

        /// <summary>
        /// Selects all files only by adding them to the SelectedItems collection.
        /// </summary>
        public void SelectAllFilesOnly()
        {
            SelectedItems.Clear();

            foreach (AFileEntry item in Items)
            {
                if (!item.Typ)
                {
                    SelectedItems.Add(item);
                }
            }

            ReRender();
        }

        /// <summary>
        /// Clears the selected items and selects only the folders from the list of items.
        /// </summary>
        public void SelectAllFoldersOnly()
        {
            SelectedItems.Clear();

            foreach (AFileEntry item in Items)
            {
                if (item.Typ)
                {
                    SelectedItems.Add(item);
                }
            }

            ReRender();
        }

        #region Wildcard selection

        /// <summary>
        /// Adds every currently displayed entry whose name matches <paramref name="matcher"/> to the
        /// selection (orthodox "gray-plus"). When <paramref name="filesOnly"/> is true, folders are
        /// skipped. Operates on the displayed <see cref="Items"/>, so it respects any active filter.
        /// </summary>
        public void SelectByPattern(Regex matcher, bool filesOnly = false)
        {
            if (matcher == null) return;
            foreach (var obj in _items)
            {
                if (obj is not AFileEntry af) continue;
                if (filesOnly && af.Typ) continue;
                if (matcher.IsMatch(af.Name) && !_selecteditems.Contains(obj))
                    _selecteditems.Add(obj);
            }
            RaiseKeyboardSelectionChanged();
            ReRender();
        }

        /// <summary>
        /// Removes every currently displayed entry whose name matches <paramref name="matcher"/> from
        /// the selection (orthodox "gray-minus").
        /// </summary>
        public void DeselectByPattern(Regex matcher, bool filesOnly = false)
        {
            if (matcher == null) return;
            _selecteditems.RemoveAll(obj =>
            {
                if (obj is not AFileEntry af) return false;
                if (filesOnly && af.Typ) return false;
                return matcher.IsMatch(af.Name);
            });
            RaiseKeyboardSelectionChanged();
            ReRender();
        }

        /// <summary>
        /// Inverts the selection over the currently displayed <see cref="Items"/>: previously selected
        /// rows become unselected and vice versa. Respects any active filter (hidden rows are untouched).
        /// </summary>
        public void InvertSelection()
        {
            var newSelection = new List<object>();
            foreach (var obj in _items)
            {
                if (obj is AFileEntry && !_selecteditems.Contains(obj))
                    newSelection.Add(obj);
            }
            _selecteditems = newSelection;
            RaiseKeyboardSelectionChanged();
            ReRender();
        }

        #endregion

        #endregion

        #region Private methods

        /// <summary>
        /// Populates test data in the canvas.
        /// </summary>
        private void PopulateTestData()
        {
            TheCanvas.Children.Clear();
            _items.Clear();

            for (int i = 0; i < 20; i++)
            {
                TestStuff tt = new TestStuff();

                tt.Name = "Lonnie Watson";
                tt.Status = "Active";
                tt.AssignedTo = "SlatriBartFast";
                tt.Priority = "High";
                //tt.DueDate = DateTime.Now.AddDays(5).ToShortDateString();
                tt.Description = "This is a test of the emergency broadcast system\n.This is only a test.";


                tt.Id = i;
                tt.DueDate = DateTime.Now.AddDays(i).ToShortDateString();
                tt.AssignedDate = DateTime.Now.AddDays(i).ToShortDateString();
                tt.Name = "Lonnie Watson " + i.ToString();

                tt.CompletedAssignedBy = "Name Of Person " + i.ToString();

                _items.Add(tt);
            }
        }

        private List<PropertyInfoModel> GetObjectSchema(object obj)
        {
            List<PropertyInfoModel> schema = new List<PropertyInfoModel>();
            Type type = obj.GetType();
            PropertyInfo[] properties = VisibleProperties(type);

            foreach (PropertyInfo property in properties)
            {
                schema.Add(new PropertyInfoModel { Name = property.Name, Type = property.PropertyType });
            }

            return schema;
        }

        /// Renders crosshairs on TheCanvas based on the current mouse position.
        /// If the current mouse position is outside the bounds of TheCanvas, the method returns without doing anything.
        private void RenderCrossHairs()
        {
            if (_curMouseY >= TheCanvas.Height || _curMouseX >= TheCanvas.Width)
                return;

            Line l1 = new Line();
            l1.Stroke = _crossHairBrush;
            l1.StrokeThickness = 1;
            l1.StartPoint = new Point(0, _curMouseY);
            l1.EndPoint = new Point(TheCanvas.Width, _curMouseY);

            TheCanvas.Children.Add(l1);

            Line l2 = new Line();
            l2.Stroke = _crossHairBrush;
            l2.StrokeThickness = 1;
            l2.StartPoint = new Point(_curMouseX, 0);
            l2.EndPoint = new Point(_curMouseX, TheCanvas.Height);

            TheCanvas.Children.Add(l2);
        }

        /// <summary>
        /// Loads an image asynchronously from a base64 string.
        /// </summary>
        /// <param name="base64">The base64 encoded image string.</param>
        /// <returns>Returns a task that represents the asynchronous loading of the image.</returns
        private async Task<Bitmap> LoadImageAsync(string base64)
        {
            byte[] bytes = Convert.FromBase64String(base64);

            using (var memoryStream = new MemoryStream(bytes))
            {
                return await Task.Run(() => Bitmap.DecodeToWidth(memoryStream, 32));
            }
        }

        /// <summary>
        /// Loads an image from a base64 string.
        /// </summary>
        /// <param name="base64">The base64 string representing the image.</param>
        /// <returns>The loaded image as a <see cref="System.Drawing.Bitmap"/> object.</returns>
        private  Bitmap LoadImage(string base64)
        {
            byte[] bytes = Convert.FromBase64String(base64);

            using (var memoryStream = new MemoryStream(bytes))
            {
                return Bitmap.DecodeToWidth(memoryStream, 32);
            }
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Handles the event when the pointer wheel is changed.
        /// </summary>
        /// <param name="sender">The object that raises the event.</param>
        /// <param name="e">The event arguments containing information about the pointer wheel change.</param>
        private void OnPointerWheelChanged(object sender, PointerWheelEventArgs e)
        {
            // Your logic here

            // Sideways: Ctrl or Shift + wheel, or a sideways swipe on a touchpad / tilt wheel. Some
            // platforms already turn Shift+wheel into a sideways delta, so use X when it's there.
            bool sidewaysModifier = e.KeyModifiers == KeyModifiers.Control || e.KeyModifiers == KeyModifiers.Shift;
            bool sidewaysGesture = e.KeyModifiers == KeyModifiers.None && e.Delta.X != 0 && Math.Abs(e.Delta.X) >= Math.Abs(e.Delta.Y);
            if (sidewaysModifier || sidewaysGesture)
            {
                if (_viewMode == GridViewMode.List && _items.Count > 0)
                {
                    double amount = e.Delta.X != 0 ? e.Delta.X : e.Delta.Y;
                    // Positive deltas scroll towards the start (left), as they do vertically (up).
                    SetHorizontalShift(_gridXShift - amount * HorizontalWheelStep);
                }
            }
            else
            {

                if (e.KeyModifiers == KeyModifiers.Alt)
                {
                    // Lets Scroll on the grid Font Size

                    if (e.Delta.Y > 0)
                    {
                        // Increase Font Size
                        GridFontSize += 1;
                        GridHeaderFontSize += 1;
                        GridTitleFontSize += 1;
                    }
                    else
                    {
                        // Decrease Font Size
                        GridFontSize += -1;
                        GridHeaderFontSize += -1;
                        GridTitleFontSize += -1;
                    }

                    ReRender();
                }
                else
                {
                    // We are scrolling Vertically. In Thumbnails mode the scrollbar counts tile ROWS
                    // (one step per notch feels right); in List mode it counts item rows.
                    int step = _viewMode == GridViewMode.Thumbnails ? 1 : _scrollMultiplier;
                    double d = TheVerticleScrollBar.Value - (e.Delta.Y * step);

                    if (d < 0)
                    {
                        d = 0;
                    }
                    else if (d > TheVerticleScrollBar.Maximum)
                    {
                        d = TheVerticleScrollBar.Maximum;
                    }

                    TheVerticleScrollBar.Value = d;

                    if (_items.Count > 0)
                    {
                        _gridYShift = (int)d;
                        ReRender();
                    }
                }
            
            }

            //this.ReRender();

            e.Handled = true; // Mark the event as handled to prevent it from bubbling up
        }

        /// <summary>
        /// Event handler for the pointer moved event.
        /// </summary>
        /// <param name="sender">The object that raised the event.</param>
        /// <param name="e">The event arguments containing the pointer information.</param
        private void OnPointerMoved(object sender, PointerEventArgs e)
        {
            // Get the current pointer position relative to the UserControl
            Point position = e.GetPosition(this);

            _lastPosition = position;

            // Begin a drag once the left button is held and the pointer has moved past the threshold
            // since a press that armed one. DoDragDrop runs its own nested loop, so fire-and-forget;
            // _isDragging guards re-entrancy.
            if (_maybeDragging && !_isDragging &&
                e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                double dx = position.X - _pressPoint.X;
                double dy = position.Y - _pressPoint.Y;
                if (Math.Abs(dx) >= DragThreshold || Math.Abs(dy) >= DragThreshold)
                {
                    _ = StartDragAsync(e);
                    return;
                }
            }

            if (_inDesignMode)
            {
                _curMouseX = (int)position.X;
                _curMouseY = (int)position.Y;
            }
            else
            {
                _curMouseX = (int)position.X - (int)TheCanvas.Bounds.Left;
                _curMouseY = (int)position.Y - (int)TheCanvas.Bounds.Top;
            }

            RecalcItemUnderMouse();
           
            if (_showCrossHairs && TheItemUnderTheMouseLast.rowID != TheItemUnderTheMouse.rowID)
            {
                if (TheItemUnderTheMouse.rowID > -1 && !_contextMenuOpen)
                {
                    //TheItemUnderTheMouseLast = null;
                    //Console.WriteLine("OldRow: " + TheItemUnderTheMouseLast.rowID + " NewRow: " + TheItemUnderTheMouse.rowID);
                    ReRender();
                }
            }
            
            this.TheItemUnderTheMouseLast.rowID = this.TheItemUnderTheMouse.rowID;
            this.TheItemUnderTheMouseLast.colID = this.TheItemUnderTheMouse.colID;
            this.TheItemUnderTheMouseLast.cellContent = this.TheItemUnderTheMouse.cellContent;
            this.TheItemUnderTheMouseLast.ItemUnderMouse = this.TheItemUnderTheMouse.ItemUnderMouse;    

            e.Handled = true; // Mark the event as handled to prevent it from bubbling up

            //// Get the current pointer position relative to the UserControl
            //Point position = e.GetPosition(this);

            ////this.CurMouseX = (int)position.X;
            //this.CurMouseX = (int)position.X - (int)TheCanvas.Bounds.Left;

            //this.CurMouseY = (int)position.Y - (int)TheCanvas.Bounds.Top;

            //for (int i = 0; i < this.TheLines.Count; i++)
            //{

            //    TCCLineMetrics tccm = this.TheLines[i];

            //    if (this.CurMouseX >= tccm.LineX &&
            //        this.CurMouseX <= tccm.LineX + tccm.LineW &&
            //        this.CurMouseY >= tccm.LineY &&
            //        this.CurMouseY <= tccm.LineH)
            //    {
            //        // we are within a Line
            //        int DateOffset = (int)((this.CurMouseX - this.DaySize) / this.DaySize);

            //        TCCDateHovered tccd =
            //            new TCCDateHovered("Date Hovered", this.BaseDate.AddDays(DateOffset), i);

            //        DateHovered?.Invoke(this, tccd);

            //    }

            //}

            //if (this.DisplayCrossHairs)
            //{
            //    this.ReRender();
            //}

        }

        /// Handles the pointer pressed event.
        /// @param sender The object that raised the event.
        /// @param e The event arguments containing information about the pointer press.
        #region Keyboard Cursor & Active Panel

        /// <summary>
        /// Index into <see cref="Items"/> of the keyboard cursor (focused row), or -1 if none.
        /// </summary>
        public int CursorIndex
        {
            get { return _cursorIndex; }
        }

        /// <summary>
        /// The item currently under the keyboard cursor, or null if the cursor is unset/out of range.
        /// </summary>
        public object? CursorItem
        {
            get
            {
                if (_cursorIndex >= 0 && _cursorIndex < _items.Count)
                    return _items[_cursorIndex];
                return null;
            }
        }

        /// <summary>
        /// True when this grid is the active panel. Setting it redraws the panel so the
        /// active-panel frame appears or disappears. Owned by the host (MainWindow), which
        /// toggles it in response to <see cref="InputElement.GotFocusEvent"/>.
        /// </summary>
        public bool IsActivePanel
        {
            get { return _isActivePanel; }
            set
            {
                if (_isActivePanel == value) return;
                _isActivePanel = value;
                ReRender();
            }
        }

        /// <summary>
        /// Estimate of how many data rows fit in the visible canvas area, used for PageUp/PageDown.
        /// Falls back to a sane minimum when metrics are not yet available.
        /// </summary>
        private int VisibleRowCount()
        {
            double viewport = CanvasHeight();
            viewport -= _gridHeaderAndTitleHeight;

            // Use the cursor row's height (or the first row's) as a representative row height.
            int rowH = 0;
            if (_rowHeights != null && _rowHeights.Length > 0)
            {
                int probe = (_cursorIndex >= 0 && _cursorIndex < _rowHeights.Length) ? _cursorIndex : 0;
                rowH = _rowHeights[probe];
            }
            if (rowH <= 0) rowH = 16;

            int rows = (int)(viewport / rowH);
            return rows < 1 ? 1 : rows;
        }

        /// <summary>
        /// Scrolls the grid so the row at <see cref="_cursorIndex"/> is fully within the viewport,
        /// keeping <see cref="_gridYShift"/> and the vertical scrollbar in sync. Row heights are
        /// variable, so the "fits below" test sums real row heights from the top visible row.
        /// </summary>
        private void EnsureCursorVisible()
        {
            // Thumbnails view: scroll by whole tile rows so the cursor's tile is on screen.
            if (_viewMode == GridViewMode.Thumbnails)
            {
                if (_cursorIndex < 0 || _thumbCols <= 0) return;
                int tileRow = _cursorIndex / _thumbCols;
                if (tileRow < _gridYShift)
                    _gridYShift = tileRow;
                else if (tileRow > _gridYShift + _thumbVisibleRows - 1)
                    _gridYShift = tileRow - _thumbVisibleRows + 1;
                if (_gridYShift < 0) _gridYShift = 0;
                TheVerticleScrollBar.Value = Math.Min(_gridYShift, TheVerticleScrollBar.Maximum);
                return;
            }

            if (_cursorIndex < 0 || _rowHeights == null || _rowHeights.Length == 0) return;

            double viewport = CanvasHeight();
            viewport -= _gridHeaderAndTitleHeight;
            if (viewport <= 0) return;

            // Cursor above the first visible row: pull the view up to it.
            if (_cursorIndex < _gridYShift)
            {
                _gridYShift = _cursorIndex;
            }
            else
            {
                // Advance the top row until the cursor's bottom edge fits within the viewport.
                while (_gridYShift < _cursorIndex)
                {
                    double h = 0;
                    for (int i = _gridYShift; i <= _cursorIndex && i < _rowHeights.Length; i++)
                        h += _rowHeights[i];
                    if (h <= viewport) break;
                    _gridYShift++;
                }
            }

            if (_gridYShift < 0) _gridYShift = 0;
            TheVerticleScrollBar.Value = _gridYShift;
        }

        /// <summary>
        /// What a refresh must keep: the cursor row and the selected rows (by name and kind, since the
        /// re-listed items are new objects) and the scroll position.
        /// </summary>
        public sealed record ViewState(string? CursorName, bool CursorIsDir,
                                       HashSet<(string Name, bool IsDir)> Selected, int YShift);

        /// <summary>Records the cursor, selection and scroll position so a re-list can put them back.</summary>
        public ViewState CaptureViewState()
        {
            var selected = new HashSet<(string, bool)>();
            foreach (var o in _selecteditems)
                if (o is AFileEntry f) selected.Add((f.Name, f.Typ));
            var cur = CursorItem as AFileEntry;
            return new ViewState(cur?.Name, cur?.Typ ?? false, selected, _gridYShift);
        }

        /// <summary>
        /// Re-applies a <see cref="ViewState"/> to the current items. Rows that no longer exist are
        /// dropped from the selection; if the cursor row is gone the cursor stays at its old index
        /// (clamped), so it lands on the neighbour rather than jumping to the top.
        /// </summary>
        public void RestoreViewState(ViewState state, int fallbackCursorIndex = -1)
        {
            if (_items.Count == 0) return;

            _selecteditems.Clear();
            int cursor = -1;
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i] is not AFileEntry f) continue;
                if (state.Selected.Contains((f.Name, f.Typ))) _selecteditems.Add(f);
                if (cursor < 0 && state.CursorName != null && f.Typ == state.CursorIsDir &&
                    string.Equals(f.Name, state.CursorName, StringComparison.Ordinal))
                    cursor = i;
            }
            if (cursor < 0 && fallbackCursorIndex >= 0) cursor = ClampIndex(fallbackCursorIndex);

            _gridYShift = Math.Max(0, Math.Min(state.YShift, _items.Count - 1));
            if (TheVerticleScrollBar != null)
                TheVerticleScrollBar.Value = Math.Min(_gridYShift, TheVerticleScrollBar.Maximum);

            _cursorIndex = cursor;
            _anchorIndex = cursor;
            if (cursor >= 0) EnsureCursorVisible();
            ReRender();
        }

        /// <summary>Clamps an index into the valid item range [0, Count-1], or -1 when empty.</summary>
        private int ClampIndex(int i)
        {
            if (_items.Count == 0) return -1;
            if (i < 0) return 0;
            if (i > _items.Count - 1) return _items.Count - 1;
            return i;
        }

        /// <summary>
        /// Moves the keyboard cursor to <paramref name="target"/> (clamped) and scrolls it into
        /// view, WITHOUT redrawing or touching selection. Callers batch their own ReRender so a
        /// combined cursor+selection change repaints only once.
        /// </summary>
        private void SetCursorNoRender(int target)
        {
            if (_items.Count == 0)
            {
                _cursorIndex = -1;
                return;
            }
            _cursorIndex = ClampIndex(target);
            EnsureCursorVisible();
        }

        /// <summary>
        /// Moves the keyboard cursor to <paramref name="target"/> (clamped to the item range),
        /// scrolls it into view, and redraws. No-op when the grid is empty.
        /// </summary>
        private void MoveCursorTo(int target)
        {
            if (_items.Count == 0)
            {
                _cursorIndex = -1;
                return;
            }

            SetCursorNoRender(target);
            ReRender();
        }

        /// <summary>Selects only the item at <paramref name="index"/> and makes it the range anchor.</summary>
        private void SelectSingle(int index)
        {
            _selecteditems.Clear();
            if (index >= 0 && index < _items.Count)
                _selecteditems.Add(_items[index]);
            _anchorIndex = index;
        }

        /// <summary>Toggles selection of the item at <paramref name="index"/> and makes it the anchor.</summary>
        private void ToggleSelect(int index)
        {
            if (index < 0 || index >= _items.Count) return;
            object item = _items[index];
            if (_selecteditems.Contains(item))
                _selecteditems.Remove(item);
            else
                _selecteditems.Add(item);
            _anchorIndex = index;
        }

        /// <summary>
        /// Replaces the selection with the contiguous range between the anchor and
        /// <paramref name="index"/> (inclusive) — the Shift-extend behaviour. The anchor is left
        /// in place so successive Shift moves grow/shrink from the same origin.
        /// </summary>
        private void ExtendSelectionTo(int index)
        {
            if (index < 0 || index >= _items.Count) return;
            if (_anchorIndex < 0 || _anchorIndex >= _items.Count) _anchorIndex = index;

            int lo = Math.Min(_anchorIndex, index);
            int hi = Math.Max(_anchorIndex, index);

            _selecteditems.Clear();
            for (int i = lo; i <= hi; i++)
                _selecteditems.Add(_items[i]);
        }

        /// <summary>Runs a command from the key map (see <see cref="KeyMap"/>).</summary>
        internal void RunShortcut(ShortcutCommand command)
        {
            switch (command)
            {
                case ShortcutCommand.NewTab: TabActionRequested?.Invoke(this, TabAction.New); break;
                case ShortcutCommand.CloseTab: TabActionRequested?.Invoke(this, TabAction.Close); break;
                case ShortcutCommand.NextTab: TabActionRequested?.Invoke(this, TabAction.Next); break;
                case ShortcutCommand.PreviousTab: TabActionRequested?.Invoke(this, TabAction.Previous); break;
                case ShortcutCommand.SwitchPanel: SwitchPanelRequested?.Invoke(this, EventArgs.Empty); break;
                case ShortcutCommand.GoUp: NavigateUpRequested?.Invoke(this, EventArgs.Empty); break;
                case ShortcutCommand.Forward: NavigateForwardRequested?.Invoke(this, EventArgs.Empty); break;
                case ShortcutCommand.SelectByPattern: RaiseSelectionAction(SelectionAction.SelectByPattern); break;
                case ShortcutCommand.DeselectByPattern: RaiseSelectionAction(SelectionAction.DeselectByPattern); break;
                case ShortcutCommand.InvertSelection: RaiseSelectionAction(SelectionAction.Invert); break;
                case ShortcutCommand.SelectAll:
                    if (_items.Count == 0) return;
                    SelectAllFilesOnly();
                    RaiseKeyboardSelectionChanged();
                    break;
                default:
                    // The rest share their names with the panel verbs the right-click menu raises.
                    if (Enum.TryParse(command.ToString(), out GridVerb verb)) RaiseVerb(verb);
                    break;
            }
        }

        /// <summary>
        /// Keyboard cursor navigation and selection for the active panel (Explorer-style):
        /// <list type="bullet">
        /// <item>Up/Down/PageUp/PageDown/Home/End move the cursor and single-select that row.</item>
        /// <item>Ctrl (or Cmd) + those keys move the cursor without changing the selection.</item>
        /// <item>Shift + those keys extend a contiguous selection from the anchor.</item>
        /// <item>Space / Insert toggle the cursor row's selection and advance one row.</item>
        /// <item>Ctrl/Cmd + A selects all files (matching the "Select All" button).</item>
        /// </list>
        /// </summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            bool shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
            // Treat Cmd (Meta) like Ctrl so the shortcuts feel native on macOS.
            bool ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Meta);

            // Commands (F-keys, tabs, undo, selection by pattern…) come from the key map, which the
            // user can change in Configuration.xml. Only cursor movement below is fixed.
            if (KeyMap.Current.TryGet(e.Key, e.KeyModifiers, out var command))
            {
                RunShortcut(command);
                e.Handled = true;
                return;
            }

            if (_items.Count == 0)
            {
                base.OnKeyDown(e);
                return;
            }

            // Enter: open the cursor row (folder → navigate, file → open/execute).
            if (e.Key == Key.Enter || e.Key == Key.Return)
            {
                ActivateCursorItem();
                e.Handled = true;
                return;
            }

            // Mark-and-advance: Space / Insert toggle the cursor row, then step down one.
            if (e.Key == Key.Space || e.Key == Key.Insert)
            {
                int cur = _cursorIndex >= 0 ? _cursorIndex : _gridYShift;
                cur = ClampIndex(cur);
                ToggleSelect(cur);
                SetCursorNoRender(cur + 1);
                ReRender();
                RaiseKeyboardSelectionChanged();
                e.Handled = true;
                return;
            }

            // Directional navigation. If nothing is focused yet, start at the top-left item.
            bool thumbs = _viewMode == GridViewMode.Thumbnails;
            int startRowItem = thumbs ? _gridYShift * Math.Max(1, _thumbCols) : _gridYShift;
            int start = _cursorIndex >= 0 ? _cursorIndex : startRowItem;
            int target;
            if (thumbs)
            {
                // 2-D movement: Up/Down step a whole row of columns; Left/Right step one tile;
                // PageUp/Down move a viewport of tile rows.
                int cols = Math.Max(1, _thumbCols);
                int page = cols * Math.Max(1, _thumbVisibleRows);
                switch (e.Key)
                {
                    case Key.Down:     target = start + cols; break;
                    case Key.Up:       target = start - cols; break;
                    case Key.Right:    target = start + 1; break;
                    case Key.Left:     target = start - 1; break;
                    case Key.PageDown: target = start + page; break;
                    case Key.PageUp:   target = start - page; break;
                    case Key.Home:     target = 0; break;
                    case Key.End:      target = _items.Count - 1; break;
                    default:
                        base.OnKeyDown(e);
                        return;
                }
            }
            else
            {
                switch (e.Key)
                {
                    case Key.Down:     target = start + 1; break;
                    case Key.Up:       target = start - 1; break;
                    case Key.PageDown: target = start + VisibleRowCount(); break;
                    case Key.PageUp:   target = start - VisibleRowCount(); break;
                    case Key.Home:     target = 0; break;
                    case Key.End:      target = _items.Count - 1; break;
                    default:
                        base.OnKeyDown(e);
                        return;
                }
            }

            SetCursorNoRender(target);

            if (shift)
                ExtendSelectionTo(_cursorIndex);   // grow/shrink range from the anchor
            else if (!ctrl)
                SelectSingle(_cursorIndex);        // plain move → single-select (Explorer)
            // ctrl (no shift): move the cursor only, leave the selection untouched.

            ReRender();
            RaiseKeyboardSelectionChanged();
            e.Handled = true;
        }

        /// <summary>
        /// Notifies the host that the selection changed via the keyboard so it can refresh the
        /// status bar. Reuses <see cref="GridItemClick"/>, whose handlers ignore the event args
        /// and recompute from <see cref="SelectedItems"/>.
        /// </summary>
        private void RaiseKeyboardSelectionChanged()
        {
            GridItemClick?.Invoke(this, TheItemUnderTheMouse);
        }

        /// <summary>
        /// Type-ahead: a printable character typed on the focused grid jumps the cursor to the first
        /// row whose name matches the accumulated buffer. Character input arrives here (not OnKeyDown)
        /// so it respects the keyboard layout. Ctrl/Cmd/Alt combos don't produce text, so they're
        /// naturally excluded.
        /// </summary>
        protected override void OnTextInput(TextInputEventArgs e)
        {
            var t = e.Text;
            if (_items.Count > 0 && !string.IsNullOrEmpty(t) && t.Length == 1 && !char.IsControl(t[0]) && t != " ")
            {
                HandleTypeAhead(t);
                e.Handled = true;
                return;
            }
            base.OnTextInput(e);
        }

        private void HandleTypeAhead(string ch)
        {
            var now = DateTime.Now;
            if ((now - _lastTypeAhead).TotalMilliseconds > TypeAheadTimeoutMs) _typeAheadBuffer = "";
            _lastTypeAhead = now;

            // Pressing the same single character again cycles through matches for that letter
            // instead of extending the buffer (the common orthodox behavior).
            bool cycle = _typeAheadBuffer.Length == 1 &&
                         string.Equals(_typeAheadBuffer, ch, StringComparison.OrdinalIgnoreCase);
            if (!cycle) _typeAheadBuffer += ch;

            string prefix = cycle ? ch : _typeAheadBuffer;
            int n = _items.Count;
            int startFrom = cycle ? _cursorIndex + 1 : 0;   // cycle from next row; a new search starts at top

            int match = -1;
            for (int i = 0; i < n; i++)
            {
                int idx = ((startFrom + i) % n + n) % n;
                if (_items[idx] is AFileEntry af && af.Name != null &&
                    af.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    match = idx;
                    break;
                }
            }

            if (cycle) _typeAheadBuffer = ch;   // keep the buffer single while cycling

            if (match >= 0)
            {
                _cursorIndex = match;
                SelectSingle(match);            // Explorer-style: the matched row becomes the selection
                EnsureCursorVisible();
                ReRender();
                RaiseKeyboardSelectionChanged();
            }
        }

        /// <summary>
        /// Raised when the user presses Backspace, asking the host to navigate this panel up one
        /// directory level. The host maps it to the same action as the panel's Back button.
        /// </summary>
        public event EventHandler NavigateUpRequested;

        /// <summary>Raised on Alt+Right — navigate forward in this panel's history.</summary>
        public event EventHandler NavigateForwardRequested;


        /// <summary>
        /// Raised when the user presses Tab, asking the host to make the other panel active.
        /// </summary>
        public event EventHandler SwitchPanelRequested;

        /// <summary>Raised for a folder-tab keyboard shortcut (Ctrl+T/W, Ctrl+Tab, Ctrl+PageUp/Down).</summary>
        public event EventHandler<TabAction> TabActionRequested;

        /// <summary>
        /// Raised when the user presses a file-verb key (F2/F5/F6/F7/F8/Del) on this panel.
        /// The host performs the operation, treating this grid as the active/source panel.
        /// </summary>
        public event EventHandler<GridVerb> VerbRequested;

        private void RaiseVerb(GridVerb v)
        {
            VerbRequested?.Invoke(this, v);
        }

        /// <summary>
        /// Raised when the user requests a wildcard-selection action (Select/Deselect/Invert) on this
        /// panel via the context menu or a hotkey. The host prompts for a pattern where needed and
        /// calls the matching engine method (<see cref="SelectByPattern"/>, etc.).
        /// </summary>
        public event EventHandler<SelectionAction> SelectionActionRequested;

        private void RaiseSelectionAction(SelectionAction a)
        {
            SelectionActionRequested?.Invoke(this, a);
        }

        /// <summary>
        /// Opens the row under the keyboard cursor as if it had been double-clicked: folders
        /// navigate, files open/execute. Reuses the existing <see cref="GridItemDoubleClick"/>
        /// wiring by raising it with a synthetic hover item pointing at the cursor row.
        /// </summary>
        public void ActivateCursorItem()
        {
            if (CursorItem == null) return;

            GridHoverItem hi = new GridHoverItem
            {
                rowID = _cursorIndex,
                colID = 0,
                cellContent = "",
                ItemUnderMouse = CursorItem
            };
            GridItemDoubleClick?.Invoke(this, hi);
        }

        #endregion

        /// <summary>
        /// Maps an X coordinate (in canvas space) to a column index, accounting for horizontal
        /// scroll. Returns -1 if past the last column.
        /// </summary>
        private int HeaderColumnAt(double x)
        {
            double edge = x + _gridXShift;
            double acc = 0;
            for (int i = 0; i < _colWidths.Length; i++)
            {
                acc += _colWidths[i];
                if (edge < acc) return i;
            }
            return -1;
        }

        private void OnPointerPressed(object sender, PointerPressedEventArgs e)
        {
            // Get the current pointer position relative to the UserControl
            //Point position = e.GetPosition(this);
            // Do something with this 411

            // Column-header click → sort by that column. Detect a press within the header band and
            // map the X position to a column; left-click sorts, right-click asks for the sort menu.
            var headerPos = e.GetPosition(TheCanvas);
            if (_colWidths != null && _colWidths.Length > 0 &&
                headerPos.Y >= _gridTitleHeight && headerPos.Y < _gridHeaderAndTitleHeight)
            {
                int hcol = HeaderColumnAt(headerPos.X);
                if (hcol >= 0)
                {
                    bool rightBtn = e.GetCurrentPoint(sender as Visual).Properties.PointerUpdateKind ==
                                    PointerUpdateKind.RightButtonPressed;
                    if (rightBtn)
                    {
                        _suppressRowContextMenu = true;   // cancel the row menu that would otherwise open
                        GridHeaderRightClicked?.Invoke(this, hcol);
                    }
                    else
                    {
                        GridHeaderClicked?.Invoke(this, hcol);
                    }
                    e.Handled = true;
                    return;
                }
            }

            if (e.GetCurrentPoint(sender as Visual).Properties.PointerUpdateKind ==
                PointerUpdateKind.RightButtonPressed)
            {
                // Right mouse button was pressed
                // Enable/disable context-specific menu items before context menu opens
                bool isUnix = Environment.OSVersion.Platform == PlatformID.Unix ||
                              Environment.OSVersion.Platform == PlatformID.MacOSX;
                PermissionsMenuItem.IsEnabled = isUnix && TheItemUnderTheMouse.ItemUnderMouse is AFileEntry;

                return;
            }

            // Arm a potential drag: remember where the press landed, the item under it, and the
            // selection as it stood BEFORE the press mutates it. If the press is on an already-selected
            // item, that pre-press snapshot lets us drag the whole (possibly multi-item) selection even
            // though the selection logic below may collapse it to a single row. Consumed by OnPointerMoved.
            //
            // Arm even when Shift/Ctrl are held so a Shift-drag (= Move) can start: a stationary
            // Shift/Ctrl click still runs the range/toggle selection below and never begins a drag,
            // because a drag only starts once the pointer moves past the threshold.
            _maybeDragging = TheItemUnderTheMouse.ItemUnderMouse is AFileEntry;
            _pressPoint = e.GetPosition(this);
            _pressedItemForDrag = TheItemUnderTheMouse.ItemUnderMouse;
            _prePressSelection = new List<object>(_selecteditems);

            // Take keyboard focus so this becomes the active panel and arrow-key navigation
            // targets this grid. Move the keyboard cursor to the clicked row so keyboard nav
            // continues from wherever the mouse just landed.
            Focus();
            if (TheItemUnderTheMouse.ItemUnderMouse != null && TheItemUnderTheMouse.rowID >= 0)
            {
                _cursorIndex = TheItemUnderTheMouse.rowID;
                _anchorIndex = _cursorIndex;
            }

            // We have a rowclicked event so fire it
            if (TheItemUnderTheMouse.ItemUnderMouse != null)
            {
                GridItemClick?.Invoke(this, TheItemUnderTheMouse);
            }

            if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
            {
                // We are CTRL clicking on items so multi select
                if (_selecteditems.Contains(TheItemUnderTheMouse.ItemUnderMouse))
                {
                    // we are unselecting an item
                    _selecteditems.Remove(TheItemUnderTheMouse.ItemUnderMouse);
                }
                else
                {
                    // we are adding the item to the selection list
                    _selecteditems.Add(TheItemUnderTheMouse.ItemUnderMouse);
                }
            }
            else
            {
                if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
                {
                    // here we want to see if we are selecting a range of items
                    if (_selecteditems.Count > 0)
                    {
                        int startrow = -1;
                        int endrow = -1;

                        foreach (AFileEntry af in _items)
                        {
                            if (af == _selecteditems[0])
                            {
                                startrow = _items.IndexOf(af);
                            }

                            if (af == TheItemUnderTheMouse.ItemUnderMouse)
                            {
                                endrow = _items.IndexOf(af);
                            }
                        }

                        if (startrow > endrow)
                        {
                            // we need to swap the start and end rows
                            int temp = startrow;
                            startrow = endrow;
                            endrow = temp;
                        }

                        _selecteditems.Clear();

                        for (int i = startrow; i <= endrow; i++)
                        {
                            _selecteditems.Add(_items[i]);
                        }
                    }
                    else
                    {
                        // we are SHIFT clicking but nothing has been selected yet
                        _selecteditems.Clear();
                        _selecteditems.Add(TheItemUnderTheMouse.ItemUnderMouse);
                    }
                }
                else
                {
                    // No modifier keys - check if clicking on already selected item
                    if (_selecteditems.Count == 1 && _selecteditems.Contains(TheItemUnderTheMouse.ItemUnderMouse))
                    {
                        // Clicking on the only selected item - deselect it
                        _selecteditems.Clear();
                    }
                    else
                    {
                        // Normal single select behavior
                        _selecteditems.Clear();
                        _selecteditems.Add(TheItemUnderTheMouse.ItemUnderMouse);
                    }
                }
            }

            // Repaint immediately so the selection highlight shows on the click itself, rather than
            // waiting for the next pointer-move to trigger a redraw.
            if (!_contextMenuOpen) ReRender();

            // Look to handle double click here
            if (e.ClickCount == 1)
            {
                _clickCounter++;
                if (_clickCounter == 2)
                {
                    OnDoubleClick(sender, e);
                    _clickCounter = 0;
                }
                else
                {
                    _doubleClickTimer.Start();
                }
            }
            else
            {
                OnDoubleClick(sender, e);
                _clickCounter = 0;
            }
        }
        
        
        // private void OnPointerPressed(object sender, PointerPressedEventArgs e)
        // {
        //     // Get the current pointer position relative to the UserControl
        //     //Point position = e.GetPosition(this);
        //     // Do something with this 411
        //     
        //     if (e.GetCurrentPoint(sender as IInputElement).Properties.PointerUpdateKind == PointerUpdateKind.RightButtonPressed)
        //     {
        //         // Right mouse button was pressed
        //         // Handle the right button click here
        //         // Just bail here and pass it off to the context menu
        //
        //         return;
        //     }
        //
        //     // We have a rowclicked event so fire it
        //     if (TheItemUnderTheMouse.ItemUnderMouse != null)
        //     {
        //         GridItemClick?.Invoke(this, TheItemUnderTheMouse);
        //     }
        //
        //     if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
        //     {
        //         // We are CTRL clicking on items so multi select
        //         if (_selecteditems.Contains(TheItemUnderTheMouse.ItemUnderMouse))
        //         {
        //             // we are unselecting an item
        //             _selecteditems.Remove(TheItemUnderTheMouse.ItemUnderMouse);    
        //         }
        //         else
        //         {
        //             // we are adding the item to the selection list
        //             _selecteditems.Add(TheItemUnderTheMouse.ItemUnderMouse);
        //
        //         }
        //     }
        //     else
        //     {
        //         if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
        //         {
        //             // here we want to see if we are selecting a range of items
        //             if (_selecteditems.Count > 0)
        //             {
        //                 int startrow = -1;
        //                 int endrow = -1;
        //                 
        //                 foreach (AFileEntry af in _items)
        //                 {
        //                     if (af == _selecteditems[0])
        //                     {
        //                         startrow = _items.IndexOf(af);
        //                     }
        //                     
        //                     if (af == TheItemUnderTheMouse.ItemUnderMouse)
        //                     {
        //                         endrow = _items.IndexOf(af);
        //                     }
        //                 }
        //                 
        //                 if (startrow > endrow)
        //                 {
        //                     // we need to swap the start and end rows
        //                     int temp = startrow;
        //                     startrow = endrow;
        //                     endrow = temp;
        //                 }   
        //                 
        //                 _selecteditems.Clear();
        //                 
        //                 for (int i = startrow; i <= endrow; i++)
        //                 {
        //                     _selecteditems.Add(_items[i]);
        //                 }   
        //                 
        //             }
        //             else
        //             {
        //                 // we are SHIFT clicking but nothing has been selected yet
        //                 _selecteditems.Clear();
        //                 _selecteditems.Add(TheItemUnderTheMouse.ItemUnderMouse);
        //                 
        //             }
        //         }
        //         else
        //         {
        //             // we are not CTRL clicking so single select
        //             _selecteditems.Clear();
        //             _selecteditems.Add(TheItemUnderTheMouse.ItemUnderMouse);
        //         }
        //
        //         // // we are not CTRL clicking so single select
        //         // _selecteditems.Clear(); 
        //         // _selecteditems.Add(TheItemUnderTheMouse.ItemUnderMouse);   
        //
        //     }
        //     // Look to handle double click here
        //
        //     if (e.ClickCount == 1)
        //     {
        //         _clickCounter++;
        //         if (_clickCounter == 2)
        //         {
        //             OnDoubleClick(sender, e);
        //             _clickCounter = 0;
        //         }
        //         else
        //         {
        //             _doubleClickTimer.Start();
        //         }
        //     }
        //     else
        //     {
        //         OnDoubleClick(sender, e);
        //         _clickCounter = 0;
        //     }
        //
        // }

        /// <summary>
        /// Event handler for double-click event.
        /// </summary>
        /// <param name="sender">The object that triggered the event.</param>
        /// <param name="e">The event arguments that contain information about the double-click event.</param>
        private void OnDoubleClick(object? sender, PointerPressedEventArgs e)
        {
            // Handle double-click event here

            if (TheItemUnderTheMouse.ItemUnderMouse != null)
            {
                GridItemDoubleClick?.Invoke(this, TheItemUnderTheMouse);
            }

            //Console.WriteLine("Double-click detected");
        }

        /// <summary>
        /// Event handler for the <see cref="UIElement.PointerReleased"/> event.
        /// </summary>
        /// <param name="sender">The object that raised the event.</param>
        /// <param name="e">The event data.</param>
        private void OnPointerReleased(object sender, PointerReleasedEventArgs e)
        {
            // A plain release ends any armed-but-not-started drag.
            _maybeDragging = false;
        }

        /// <summary>
        /// Begins a panel-to-panel drag of the current selection. Runs Avalonia's cross-platform
        /// <see cref="DragDrop.DoDragDrop"/> with a private in-process payload (Copy allowed by default,
        /// Move when the drop side sees Shift).
        /// </summary>
        private async Task StartDragAsync(PointerEventArgs e)
        {
            _isDragging = true;
            _maybeDragging = false;
            try
            {
                // If the press landed inside a multi-item selection, restore that selection (the press
                // may have collapsed it) so the grid shows exactly what is being dragged.
                if (_pressedItemForDrag != null && _prePressSelection.Count > 1 &&
                    _prePressSelection.Contains(_pressedItemForDrag))
                {
                    _selecteditems = new List<object>(_prePressSelection);
                    ReRender();
                }

                var entries = _selecteditems.OfType<AFileEntry>().ToList();
                if (entries.Count == 0) return;

                var payload = new InternalDragPayload { SourcePath = SourcePath, Entries = entries };
#pragma warning disable CS0618 // Object-carrying drag format; see InternalDragFormat remarks.
                var data = new DataObject();
                data.Set(InternalDragFormat, payload);

                // The system's file list too, so the files can be dropped into other programs (a file
                // manager, an editor, a mail). Only files on this computer: others can't open archive
                // or cloud paths.
                if (OutsideDragItems != null && await OutsideDragItems(entries) is { Count: > 0 } items)
                {
                    data.Set(DataFormats.Files, items);
                    data.Set(DataFormats.Text, string.Join(Environment.NewLine, items.Select(i => Avalonia.Platform.Storage.StorageProviderExtensions.TryGetLocalPath(i)).OfType<string>()));
                }

                await DragDrop.DoDragDrop(e, data, DragDropEffects.Copy | DragDropEffects.Move);
#pragma warning restore CS0618
            }
            catch
            {
                // A failed drag must never crash the panel.
            }
            finally
            {
                _isDragging = false;
                _dropHighlightItem = null;
                _dragIndicatorText = null;
                _dragIndicatorX = -1;
                _dragIndicatorY = -1;
                _lastDragOverMove = false;
                ReRender();
            }
        }

        /// <summary>Highlights the folder row under the pointer (if any) and sets Copy/Move by modifier.</summary>
        private void OnDragOver(object sender, DragEventArgs e)
        {
#pragma warning disable CS0618 // Object-carrying drag format; see InternalDragFormat remarks.
            if (!e.Data.Contains(InternalDragFormat) && !e.Data.Contains(DataFormats.Files))
#pragma warning restore CS0618
            {
                e.DragEffects = DragDropEffects.None;
                return;
            }

            bool move = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
            e.DragEffects = move ? DragDropEffects.Move : DragDropEffects.Copy;
            _lastDragOverMove = move;

            object hovered = ResolveRowUnderDrag(e); // also updates _curMouseX/_curMouseY
            object newHighlight = hovered is AFileEntry af && af.Typ ? hovered : null;
            string newIndicator = move ? "Move" : "Copy";

            // Redraw when the target folder or the Copy/Move label changes, or the cursor moved far
            // enough that the floating badge should follow it (throttled to avoid per-pixel churn).
            bool changed = !ReferenceEquals(newHighlight, _dropHighlightItem) ||
                           newIndicator != _dragIndicatorText;
            bool moved = Math.Abs(_curMouseX - _dragIndicatorX) >= 6 ||
                         Math.Abs(_curMouseY - _dragIndicatorY) >= 6;

            _dropHighlightItem = newHighlight;
            _dragIndicatorText = newIndicator;
            _dragIndicatorX = _curMouseX;
            _dragIndicatorY = _curMouseY;

            if (changed || moved) ReRender();

            e.Handled = true;
        }

        private void OnDragLeave(object sender, DragEventArgs e)
        {
            if (_dropHighlightItem != null || _dragIndicatorText != null)
            {
                _dropHighlightItem = null;
                _dragIndicatorText = null;
                _dragIndicatorX = -1;
                _dragIndicatorY = -1;
                ReRender();
            }
        }

        /// <summary>Resolves the drop target folder and raises <see cref="FilesDropped"/> for the host.</summary>
        private void OnDrop(object sender, DragEventArgs e)
        {
            _dropHighlightItem = null;
            _dragIndicatorText = null;

#pragma warning disable CS0618 // Object-carrying drag format; see InternalDragFormat remarks.
            if (!e.Data.Contains(InternalDragFormat) ||
                e.Data.Get(InternalDragFormat) is not InternalDragPayload payload ||
                payload.Entries == null || payload.Entries.Count == 0)
            {
                // Files dragged in from another program.
                var outside = e.Data.GetFiles()?.Select(i => Avalonia.Platform.Storage.StorageProviderExtensions.TryGetLocalPath(i)).OfType<string>().ToList();
#pragma warning restore CS0618
                if (outside is { Count: > 0 })
                {
                    object over = ResolveRowUnderDrag(e);
                    OutsideFilesDropped?.Invoke(this, new OutsideFilesDroppedEventArgs
                    {
                        Paths = outside,
                        TargetSubfolder = over is AFileEntry folder && folder.Typ ? folder.Name : "",
                        Move = _lastDragOverMove || e.KeyModifiers.HasFlag(KeyModifiers.Shift),
                    });
                    e.Handled = true;
                }
                ReRender();
                return;
            }

            // Report the hovered folder (if any) by name; the host resolves it against the panel's
            // authoritative current path. Dropping onto a file/empty area targets the current dir.
            object hovered = ResolveRowUnderDrag(e);
            string subfolder = hovered is AFileEntry af && af.Typ ? af.Name : "";

            FilesDropped?.Invoke(this, new FilesDroppedEventArgs
            {
                Entries = payload.Entries,
                SourcePath = payload.SourcePath,
                TargetSubfolder = subfolder,
                // Use the effect the badge last showed (DragOver's live Shift read) so the outcome
                // matches what the user saw; fall back to the drop event's own modifier state.
                Move = _lastDragOverMove || e.KeyModifiers.HasFlag(KeyModifiers.Shift),
            });

            ReRender();
            e.Handled = true;
        }

        // Maps a drag pointer position to the grid row beneath it, reusing the hover hit-test.
        private object ResolveRowUnderDrag(DragEventArgs e)
        {
            Point p = e.GetPosition(this);
            _curMouseX = (int)p.X - (int)TheCanvas.Bounds.Left;
            _curMouseY = (int)p.Y - (int)TheCanvas.Bounds.Top;
            RecalcItemUnderMouse();
            return TheItemUnderTheMouse.ItemUnderMouse;
        }

        // Draws the floating "Copy"/"Move" badge next to the cursor during a drag over this panel.
        private void DrawDragIndicator()
        {
            if (BackingCanvas == null || string.IsNullOrEmpty(_dragIndicatorText) ||
                _dragIndicatorX < 0 || _dragIndicatorY < 0)
                return;

            var measure = new FormattedText(_dragIndicatorText, CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight, _gridTypeface, _gridFontSize, Brushes.White);

            const double padX = 6, padY = 3, gap = 16;
            double boxW = measure.Width + padX * 2;
            double boxH = measure.Height + padY * 2;

            // Sit to the lower-right of the cursor, but keep the whole badge inside the canvas.
            double x = _dragIndicatorX + gap;
            double y = _dragIndicatorY + gap;
            if (x + boxW > BackingCanvas.Width) x = _dragIndicatorX - boxW - 4;
            if (y + boxH > BackingCanvas.Height) y = _dragIndicatorY - boxH - 4;
            if (x < 0) x = 0;
            if (y < 0) y = 0;

            var box = new Rectangle
            {
                Width = boxW,
                Height = boxH,
                RadiusX = 3,
                RadiusY = 3,
                Fill = new SolidColorBrush(Color.FromArgb(230, 40, 40, 40)),
            };
            Canvas.SetLeft(box, x);
            Canvas.SetTop(box, y);
            BackingCanvas.Children.Add(box);

            var label = new TextBlock
            {
                Text = _dragIndicatorText,
                FontSize = _gridFontSize,
                Foreground = Brushes.White,
                FontFamily = _gridTypeface.FontFamily,
            };
            Canvas.SetLeft(label, x + padX);
            Canvas.SetTop(label, y + padY);
            BackingCanvas.Children.Add(label);
        }

        /// <summary>
        /// Event handler for when the pointer enters the control.
        /// </summary>
        /// <param name="sender">The object that fired the event.</param>
        /// <param name="e">The event arguments containing information about the pointer.</param>
        private void OnPointerEntered(object sender, PointerEventArgs e)
        {
            //this.ShowCrossHairs = true;

            _mouseInControl = true;
            if (!_contextMenuOpen) ReRender();

            e.Handled = true;
        }

        /// <summary>
        /// Handles the event when the pointer exits the control.
        /// </summary>
        /// <param name="sender">The object that raised the event.</param>
        /// <param name="e">The event arguments for the pointer event.</param>
        private void OnPointerExited(object sender, PointerEventArgs e)
        {
            //this.ShowCrossHairs = false;

            //this.ReRender();
            
            ToolTip.SetIsOpen(this,false);

            _mouseInControl = false;
            _curMouseX = -1;
            _curMouseY = -1;
            if (!_contextMenuOpen) ReRender();

            e.Handled = true;
        }

        /// <summary>
        /// Event handler for the Scroll event of the vertical scroll bar.
        /// </summary>
        /// <param name="sender">The object that raised the event.</param>
        /// <param name="e">A <see cref="ScrollEventArgs"/> object that contains the event data.</param>
        private void TheVerticleScrollBar_Scroll(object? sender, ScrollEventArgs e)
        {
            _gridYShift = 0;

            if (_items.Count > 0)
            {
                _gridYShift = (int)e.NewValue;
                ReRender();
            }

            //throw new NotImplementedException();
        }

        /// <summary>
        /// Event handler for the scroll event of the horizontal scroll bar.
        /// Adjusts the horizontal position of the grid based on the new scroll value.
        /// </summary>
        /// <param name="sender">The object that triggered the event.</param>
        /// <param name="e">The scroll event arguments.</param>
        /// <remarks>
        /// The scrollbar works in pixels: its value is how far the columns are shifted left, and its
        /// maximum is how much wider the columns are than the panel (see <see cref="UpdateHorizontalScrollRange"/>).
        /// </remarks>
        private void TheHorizontalScrollBar_scroll(object? sender, ScrollEventArgs e)
        {
            if (_items.Count > 0) SetHorizontalShift(e.NewValue);
        }

        /// <summary>Pixels moved per mouse-wheel notch when scrolling sideways.</summary>
        private const int HorizontalWheelStep = 48;

        /// <summary>Total width of all columns, in pixels.</summary>
        private int ContentWidth()
        {
            int total = 0;
            if (_colWidths != null)
                foreach (int w in _colWidths) total += w;
            return total;
        }

        private double ViewportWidth() => CanvasWidth();

        // The canvas's size as SetGridSize last set it. Bounds lags behind until the next layout
        // pass, so drawing straight after a resize from Bounds drew the active-panel frame (and laid
        // out thumbnails and scrolling) for the old size. Bounds is only the fallback for when no
        // size has been set.
        private double CanvasWidth()
            => !double.IsNaN(TheCanvas.Width) && TheCanvas.Width > 0 ? TheCanvas.Width : TheCanvas.Bounds.Width;

        private double CanvasHeight()
            => !double.IsNaN(TheCanvas.Height) && TheCanvas.Height > 0 ? TheCanvas.Height : TheCanvas.Bounds.Height;

        /// <summary>How far the columns can shift left: the part that doesn't fit, or 0 if they all fit.</summary>
        private int MaxHorizontalShift()
        {
            double viewport = ViewportWidth();
            if (double.IsNaN(viewport) || viewport <= 0) return 0;
            return Math.Max(0, ContentWidth() - (int)viewport);
        }

        /// <summary>
        /// Sizes the horizontal scrollbar to the columns: the thumb shows how much of their width is
        /// visible, and it's disabled when everything fits. Also pulls the shift back in range when
        /// the columns got narrower or the panel wider, so the last column stays at the right edge
        /// instead of leaving empty space.
        /// </summary>
        private void UpdateHorizontalScrollRange()
        {
            int max = MaxHorizontalShift();
            if (_gridXShift > max) _gridXShift = max;
            if (_gridXShift < 0) _gridXShift = 0;

            double viewport = ViewportWidth();
            TheHorizontalScrollBar.Minimum = 0;
            TheHorizontalScrollBar.Maximum = max;
            TheHorizontalScrollBar.ViewportSize = double.IsNaN(viewport) || viewport <= 0 ? 1 : viewport;
            TheHorizontalScrollBar.SmallChange = HorizontalWheelStep;
            TheHorizontalScrollBar.LargeChange = Math.Max(HorizontalWheelStep, viewport * 0.9);
            TheHorizontalScrollBar.IsEnabled = max > 0;
            if (TheHorizontalScrollBar.Value != _gridXShift) TheHorizontalScrollBar.Value = _gridXShift;
        }

        /// <summary>Shifts the columns to <paramref name="pixels"/> (clamped) and redraws if it changed.</summary>
        private void SetHorizontalShift(double pixels)
        {
            int target = (int)Math.Round(Math.Clamp(pixels, 0, MaxHorizontalShift()));
            if (TheHorizontalScrollBar.Value != target) TheHorizontalScrollBar.Value = target;
            if (target == _gridXShift) return;
            _gridXShift = target;
            ReRender();
        }

        /// <summary>
        /// Event handler for the DoubleClickTimer's Tick event.
        /// Resets the click counter and stops the DoubleClickTimer.
        /// </summary>
        /// <param name="sender">The object that triggered the event.</param>
        /// <param name="e">The EventArgs containing event data.</param>
        private void DoubleClickTimer_Tick(object? sender, EventArgs e)
        {
            _clickCounter = 0;
            _doubleClickTimer.Stop();
        }

        #region Context Menu Handlers

        /// <summary>
        /// Event handler for when Option1 button is clicked.
        /// Increases the font size of the grid elements by 1.
        /// </summary>
        /// <param name="sender">The object that raised the event.</param>
        /// <param name="e">Event arguments for the event.</param>
        // Panel-wide: sizes every folder in this panel, regardless of what the mouse is over.
        private void CalculateAllSizes_Click(object sender, RoutedEventArgs e)
        {
            GridContextCalculateAllSizes?.Invoke(this, EventArgs.Empty);
        }

        private void Permissions_Click(object sender, RoutedEventArgs e)
        {
            if (TheItemUnderTheMouse.ItemUnderMouse is AFileEntry)
            {
                GridContextPermissions?.Invoke(this, TheItemUnderTheMouse);
            }
        }

        private void CopyPath_Click(object sender, RoutedEventArgs e)
        {
            if (TheItemUnderTheMouse.ItemUnderMouse is AFileEntry)
            {
                GridContextCopyPath?.Invoke(this, TheItemUnderTheMouse);
            }
        }

        private void ViewFile_Click(object sender, RoutedEventArgs e)
        {
            // Only meaningful for files, not folders.
            if (TheItemUnderTheMouse.ItemUnderMouse is AFileEntry af && !af.Typ)
            {
                GridContextView?.Invoke(this, TheItemUnderTheMouse);
            }
        }

        private void CopyFullPath_Click(object sender, RoutedEventArgs e)
        {
            if (TheItemUnderTheMouse.ItemUnderMouse is AFileEntry)
            {
                GridContextCopyFullPath?.Invoke(this, TheItemUnderTheMouse);
            }
        }

        // Opens a terminal in this panel's folder. No item check — right-clicking empty
        // space in the panel should work too.
        private void TerminalHere_Click(object sender, RoutedEventArgs e)
        {
            GridContextTerminalHere?.Invoke(this, EventArgs.Empty);
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.Refresh);

        private void Undo_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.Undo);

        private void Checksums_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.Checksums);
        private void CompareFiles_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.CompareFiles);
        private void FlatView_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.FlatView);
        private void FindDuplicates_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.FindDuplicates);
        private void SetAttributes_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.SetAttributes);
        private void DiskUsage_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.DiskUsage);
        private void EditLabels_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.EditLabels);
        private void ImageTools_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.ImageTools);
        private void SplitFile_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.SplitFile);
        private void JoinFiles_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.JoinFiles);
        private void SyncBrowse_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.SyncBrowse);
        private void CopyToClipboard_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.CopyToClipboard);
        private void CutToClipboard_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.CutToClipboard);
        private void PasteFromClipboard_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.PasteFromClipboard);
        private void FolderSizes_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.FolderSizes);
        private void ExportListing_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.ExportListing);
        private void FolderRules_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.FolderRules);
        private void Catalogues_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.Catalogues);
        private void SecureDelete_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.SecureDelete);
        private void SyncJobs_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.SyncJobs);
        private void ReplaceInFiles_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.ReplaceInFiles);
        private void Trash_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.Trash);
        private void Slideshow_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.Slideshow);
        private void HexEditor_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.HexEditor);
        private void MediaTools_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.MediaTools);
        private void Devices_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.Devices);
        private void ConnectServer_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.ConnectServer);
        private void LinuxServers_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.LinuxServers);
        private void DesktopIntegration_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.DesktopIntegration);
        private void CheckUpdates_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.CheckUpdates);
        private void SystemTags_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.SystemTags);
        private void RunScript_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.RunScript);
        private void PreviousVersions_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.PreviousVersions);
        private void SimilarPhotos_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.SimilarPhotos);
        private void PhotoPrivacy_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.PhotoPrivacy);
        private void PdfTools_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.PdfTools);
        private void ExtractHere_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.ExtractHere);
        private void TestArchive_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.TestArchive);
        private void AdminDelete_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.AdminDelete);
        private void AdminCopy_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.AdminCopy);
        private void AdminMove_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.AdminMove);
        private void AdminRename_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.AdminRename);
        private void AdminNewFolder_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.AdminNewFolder);
        private void CopyShareLink_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.CopyShareLink);
        private void Settings_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.Settings);
        private void GoToFolder_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.GoToFolder);
        private void FolderTree_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.FolderTree);

        /// <summary>Raised when a colour is picked under right-click → Label (None clears the colour).</summary>
        public event EventHandler<LabelColour>? LabelColourRequested;

        private void LabelColour_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem { Tag: string name } && Enum.TryParse(name, out LabelColour colour))
                LabelColourRequested?.Invoke(this, colour);
        }

        /// <summary>Shows whether synced browsing is on, as a tick on its menu item.</summary>
        public void SetSyncBrowseChecked(bool on)
        {
            var item = this.FindControl<MenuItem>("SyncBrowseMenuItem");
            if (item != null) item.Header = (on ? "✓ " : "") + "Synced Browsing";
        }

        private void GoToLinkTarget_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.GoToLinkTarget);

        private void MakeLink_Click(object sender, RoutedEventArgs e) => RaiseVerb(GridVerb.MakeLink);

        /// <summary>
        /// Sets the right-click Undo item's text ("Undo rename of 3 items"), or disables it when
        /// <paramref name="description"/> is null because there is nothing to undo.
        /// </summary>
        public void SetUndoDescription(string? description)
        {
            if (UndoMenuItem == null) return;
            UndoMenuItem.Header = description == null ? "Undo" : "Undo " + description;
            UndoMenuItem.IsEnabled = description != null;
        }

        private void SelectByPattern_Click(object sender, RoutedEventArgs e)
            => RaiseSelectionAction(SelectionAction.SelectByPattern);

        private void DeselectByPattern_Click(object sender, RoutedEventArgs e)
            => RaiseSelectionAction(SelectionAction.DeselectByPattern);

        private void InvertSelection_Click(object sender, RoutedEventArgs e)
            => RaiseSelectionAction(SelectionAction.Invert);

        private void Option1_Click(object sender, RoutedEventArgs e)
        {
            this.GridFontSize += 1;
            this.GridTitleFontSize += 1;
            this.GridHeaderFontSize += 1;
            
            

        }

        /// <summary>
        /// Event handler for clicking on Option 2.
        /// Decreases the font size of the grid, title and header by 1.
        /// </summary>
        /// <param name="sender">The object that raised the event.</param>
        /// <param name="e">The event arguments.</param>
        private void Option2_Click(object sender, RoutedEventArgs e)
        {
            // Implement the action for Option 2
            
            this.GridFontSize += -1;
            this.GridTitleFontSize += -1;
            this.GridHeaderFontSize += -1;
            
        }

        #endregion

        #endregion

        #region Events Exposed

        /// <summary>
        /// Event that is triggered when hovering over a grid item.
        /// </summary>
        /// <remarks>
        /// The <see cref="GridHover"/> event is raised when the user hovers over an item in the grid.
        /// You can handle this event to perform certain actions when the user interacts with the grid items in a hover state.
        /// </remarks>
        /// <param name="sender">The object that triggered the event.</param>
        /// <param name="e">An instance of the <see cref="GridHoverItem"/> class containing information about the grid item being hovered.</param>
        public event EventHandler<GridHoverItem> GridHover;

        /// <summary>
        /// Event triggered when a grid item is double-clicked.
        /// </summary>
        /// <remarks>
        /// This event is raised when a grid item in the user interface is double-clicked.
        /// </remarks>
        /// <seealso cref="GridHoverItem"/>
        /// <seealso cref="EventHandler{TEventArgs}"/>
        public event EventHandler<GridHoverItem> GridItemDoubleClick;

        /// <summary>
        /// Represents the event that is raised when a grid item is clicked.
        /// </summary>
        /// <param name="sender">The object that raised the event.</param>
        /// <param name="e">A GridHoverItem object that contains event data.</param>
        public event EventHandler<GridHoverItem> GridItemClick;


        /// <summary>Raised when "Calculate All Folder Sizes" is chosen. The host computes the recursive
        /// size of every folder in this panel, so no item under the mouse is required.</summary>
        public event EventHandler GridContextCalculateAllSizes;

        public event EventHandler<GridHoverItem> GridContextPermissions;

        public event EventHandler<GridHoverItem> GridContextCopyPath;

        public event EventHandler<GridHoverItem> GridContextView;

        public event EventHandler<GridHoverItem> GridContextCopyFullPath;

        /// <summary>Raised when "Terminal Here" is chosen. The host opens a terminal in this
        /// panel's current folder, so no item under the mouse is required.</summary>
        public event EventHandler GridContextTerminalHere;

        #endregion
        
    }

    // A class used in the Grids Reflection to gather property names and types
    // for population of the column headers and data in the grid itself.
    public class PropertyInfoModel
    {
        public string Name { get; set; }
        public Type Type { get; set; }
    }

    // A class to hold the data for the GridHover event
    // This is used to pass the row and column ID's of the cell
    // that the mouse is hovering over and the content of the cell
    // as well as the object that is under the mouse from the Items list
    public class GridHoverItem
    {
        public int rowID { get; set; }
        public int colID { get; set; }
        public string cellContent { get; set; }
        public object ItemUnderMouse { get; set; }
    }

    // A dummy class used in the test rendering of content both 
    // in design mode and at runtime via test data properties
    public class TestStuff
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string TheType { get; set; }
        public string Description { get; set; }
        public string Notes { get; set; }
        public string Status { get; set; }
        public string Priority { get; set; }
        public string AssignedTo { get; set; }
        public string AssignedBy { get; set; }
        public string AssignedDate { get; set; }
        public string DueDate { get; set; }
        public string CompletedDate { get; set; }
        public string CompletedBy { get; set; }
        public string CompletedNotes { get; set; }
        public string CompletedStatus { get; set; }
        public string CompletedPriority { get; set; }
        public string CompletedAssignedTo { get; set; }
        public string CompletedAssignedBy { get; set; }

    }

    static public class ImageStrings
    {
        static public string CheckMark
        {
            get
            {
                return ""
                    + @"iVBORw0KGgoAAAANSUhEUgAAAEgAAABGCAIAAADghUVgAAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8"
                    + @"YQUAAAAJcEhZcwAADsMAAA7DAcdvqGQAABPCSURBVGhD7ZoJVFNnvsA/3KpABEKAsLjgVh2rda0oewhL"
                    + @"CCEbuFWnVfve6bwz50z73jtneqbtmb5Op8v01borIvuWQAJJWEXQalvbThefTqutrS22oOwhy81yl3zv"
                    + @"/yU+Zg6VvtKRwZkzfz/DTUIu9/f99/8Nwv+g8k+wv5XQHsx5MPZwmGUwS2PWRR45Gtvc2A3vYY7FDL6z"
                    + @"nG6MbRh7X7FZRzBFY4sTe7DlftQYB1S+n8DkcnJuB6YBDq6d47gBmhrB2IoBwYEpF6Y4K7ZfZ7u78JAd"
                    + @"uwi/m4PfpO5HMBqI4B+2Y7LxsODAgfHXbqsL3gU1Om2Ys1F46H3uT69/Xvn4+ede+q7i6XOv13zaaPOM"
                    + @"YJYz95rh4/cfGGXHHhZMDHhAMwQGFEjDD7BCsEy7091d+UHphgMytH8dakhDx5bzCuLWF6lTX1BbsN3t"
                    + @"dpJdYe5DH8MuBjMA5mSxG7DgCB7tDO7vv9X/xcsfFkcXqdHxTTOMGYIWSWDJxpkdSX7HVq85lnMd917u"
                    + @"vwbO5oZPsvcfGLgK+ApECM7hIVQshz0OzA6dxVd+fuHF6YdSUFkiOqMIbMsRVqcsK0mapdm8Vqtqdl0Y"
                    + @"xhYXZgatVuKh3P0HZsMuGiwJqMCxWAgDjvdsl47+qRS9FovKE/n1stDKdH55Wow+d16zkm+UBr20vuhW"
                    + @"PYXNjsEBEnDAlhmInsx9B+YCNUGEgLjmAufiLrE3nnz7Zd6rmyJrUkOrUkJ04vBWRfiZfH9DDqpKQyUp"
                    + @"//H+GzdwF2Zc4JGefgeAgcIZ7JoyMHAGEtlJDGRYTIMFUpi2srZhjPvBmBgGWwa+cF1a3bIXFT4i1MsX"
                    + @"FCX4t+bw3toVdkq2pGIr3wCeti6lcavvbN+XKQMjnkDCHccybppkKuJW8NBlB+vDeHikG/cIjmSi2ky+"
                    + @"SfGgJndemyqgRrSoZXuERsbTyUNatocfTD2H3/ad7fsydaYItQVEMI51esMeWN+dAAi66r416OmefUCM"
                    + @"WqSoZPPiBnlknWTO2fyY6sxl5eJAUwY6p0D7txR8ZWBI3XF3mTowGmoEFpIVLGKWgOT1K0yZu/BNv9cS"
                    + @"kSkL1abFt+yKrcxEJvEM0FutbF5l0szzWagmTqV/yg3l1wjZnbvK1IE5KchXUFhAFr6TglkSLT6zf7ig"
                    + @"RIXO5SFN6opq6Zrq3DCtJLA5N7o+f742J7glC7UkRReKKTyIRxgP2ZK7y9SBMU6o/kjRxHAYzJHhwLeu"
                    + @"4K5l9TtntahRWfw6vXq9VolOrOe3bV1SqVxYLRM2KZE2Bb25wTjUjmkbvg3F4rgyhWBuN9R8YIpQtjs9"
                    + @"kIXPD33wy/f+gIriQozy6JpMYWFSVH1u9PnH0OFNyxoeC6xJDWyV+x1JeLz21xAxe7+57o0/48rUgbko"
                    + @"ACOqgnLJAa4ysv+jAshXoZrs+SXpC4zy2WcVsxqyY8tyH257EpnyZp0Wo6r4JceUNjyEaUgPYMZQy0PA"
                    + @"ubtMGRgLgYPj+qF+Aj+x2sttZ1DBSqFuy3xNVrRRwTPmBuhy5xl3PNi4O0qjCq7IRh2isNc3vt99FkPD"
                    + @"YgMzhgYNduY+DB4MHnE4IHW5hgZuYfODh3LmG2SzNHExOpmgLjtAmxV9eqdAK/MvEi1o2RZqVKA3Vz31"
                    + @"0WvD+Baoy+Mi5T8UGRhy+zgydWDQOsFjz2037k996+mgk8mxhxMCWqVhDfJQvYyvzYpt2za3WjSzLCG6"
                    + @"c6ufJnn9wfxruIeF5E3KYjzsAr/kANJ3su/LlIFZIG6Ah9GWVz85gIpWBxvEscVp/EZ1oEEpbMxf3JQf"
                    + @"rknn69Mj2xX+dWno5HrjlU4nphmKglwHdthvh89Ds3z/gQ3BfzPdQ38ReGwTqtnAM6ZGd+RHVcv9Tepw"
                    + @"g2rlmZ3+JZvDmqXR7Wq//WuyLvyKxEDI6BTrm3l4gwapM8nPu8kUgnGMe1Be82+zm7PnlG4Kb8yaeTp3"
                    + @"frUyuHkbrzJzSZM6qFYUaMwKKBU9dDj3Ir5MQqCZDGoAcISoGwTatvtPYyzu/f3/nJh2IjXAKF/cmOdf"
                    + @"nBTepg6uzQ5t2hZclRlWkx7eKkealOACyf6Py0mbRnscLpLToVZ2gR1yZJZFjZ/Lpi54MFcjqnORRhSt"
                    + @"VYdWy2L0qvk1UtAe9CPRDUr/4oSwDhUqTVhZt6cb4ozFTXgwZ8XQcdHehstNOVxQZ44nkw/G4V7OAdeE"
                    + @"Ybvt1DDm4CkEgHmmPOiyBFppWG0OHEQ1KCPrFeF1shXlaoFeFViWFtGajw5t+bDvXWy13fKM3Dnbj5ZJ"
                    + @"B3OQ8pbgkQUR2u2AmrDmUhO/RgILwCJ0uYDkA4PjKL1KWCWJaM5DB9Y9/eHr39E3yDm8Pc6EZNLBRsAR"
                    + @"wHZsHqjioV3GbtcN5otVFdt45eKQ6ixQEfDAAqXBMawHTFkPmvID6qThB9IG8DcUtvVBFBy37RpX/gY+"
                    + @"RnMulvaQbovUu9jyVPuzqGgN1ISgn2iDChbwwFNYoMDpDckLz++ceTD+0MclmLU5MTMA5xj2nWoCMvlg"
                    + @"LsaMWZK1iDVxNd1tYSeTp9WuBxUBUoxRDeoCNwMqn7MJ9KmoakuG9kkyBXaB3Xo/6PjBSv5uMvlgDjKm"
                    + @"Bt932cx9uH9Z8dbp2rRQnQgYfAv0Bhoj3tWgBM5YfTZ6bVXrwDuYooet0IwCIMTDCcukg0HZRLacdXRR"
                    + @"V5///Ch6Y12gSSGsI3ECeEBLcAB4o24mqBbvO/0bJ3iV92YLqTIYD7nhMEGZdLAu+N9jx1bzFfzJ7KOb"
                    + @"AvTZAWVZQsNuXwwEEuABXcEjxBKoM1BBnAV3Y87eCxkYXHIEQ+tl5gZ9Z/vxQsCc5iFSTXI0zZJpOaz+"
                    + @"AdgxqwvbLn/9Tvt72n7nDQpbe60WeAtinI22uj1OF6b7OKsFthTsH7YUanXQDAQ+J8mh8IIFQ/pykxre"
                    + @"4rZgc+gJCaqOE7TIIRELdbkRpjwIFZG10hiDIsIkC6yXTKsTo7L4c+fO9fb2+i6OYe6UgqMHP14QNTQA"
                    + @"2cXMQtkM+RzSO+udQOA+/M3eU7+IeTkh6Lgo5M2kZ959k7SuQ2aby84yULOR33V6W2Di1zaWZkg3QTA8"
                    + @"UJkykJHdHtgslqFgCxy/Mv4uskw2Q5/BN0oFVRkxxvzpleLVF54QVmSEVKXFnH8UFcUJG1Sx5XKb7c+h"
                    + @"nf6/ruSngIGuhmjIFbibZd12qDQZ2tHfQ13PKs0LO7YZtaSiDzJQ5c/mHt186IMDGN8k9xvhr4CR0AQE"
                    + @"dOiENpZ4EcORewnkHVgko5L34E+Y38FfoBfWR2ll8yE76ST8epmwPm9GvXShMW95rQJeQYb0kM4dvJc3"
                    + @"H7xa4rssELfb/RN4RgWBBdox2+VyEVuCrDHc8ym+vLkwFxU9PPetXNSUgBrjoi+q5xQ+En044YVbJ92A"
                    + @"BSQWGpvBuwmjhYZCjoAx5FRkTuiAdyjv7MkFT7/eYtiLtCmC2szlpRkxOqnw9I7AquyQzkcfOLblYUNe"
                    + @"RIMUNaQHmfIzCve68aDH44FrcTphu2BvfrogX09jN1PkOoYGv/N8GfnGFqTdMOesGmlS5xTFz6tMX6qR"
                    + @"CqsyZ1aIUYVIf73TDA4IpmhnfR4EinGDylja6XH65oQOoPLeKwEjL7x6BL2ybNoH+bzatJVlkoV1uWGt"
                    + @"eTxNztzGPKE2Z2GNZK42LahNjf5r4x/Za9g9tqwFTpYl+zZRQXBZNOUGC+RGbvfgbxb+Nj7QKEWtCfMq"
                    + @"cgUn0x9u3bvx/JOhlRK+Jje6ZSc6lbzqsLK6/wyJVeBAFAvWCPtiI/cRXQ4WAgbhxDbobcmc8O2Ry4uP"
                    + @"Js2qSkYGUaA+Y2m9KkYrnavJEjapgytzlrbv4mlEYQZIXGuf6HjRAuf03o4dlZ9MBULAIK8zzoHr+NqC"
                    + @"wymEqjhuUedjK2vVi3UqXnkGKkmeo88Ja1RFN8iXGBTo8Mqk5n/R3monegPxdn7kz7O0jXWSDYfnFCjL"
                    + @"8bH7sz0dv0VHVi1ozvMvTOI3KYNN8ghQvkYiaJQvrc4LbcidYUwPN0qXvZ7chbttsC1g22DR0Gt5PHAA"
                    + @"wQMOyF+ZuCArXB6De103RJXbkCEeNW2Oad0Rd0A9UycKapKGtSoi2pRRLUq+PpOvTZnXJEEXM9ErSyRF"
                    + @"ez+13yA2DMqiIPqB/ggYCRawxTaIZpaKm/W8VzehC6rQ4vT1tTvD2x9F2vQwrfShxm1zNKKNtbumlaeg"
                    + @"RpHfqQ3Hu0tv2z+HgOOAMPQ91wI2u32sif6/gmDfndj1Ee6e+ft1YO4hBklMY15EjUJQnxvWIA83KHwL"
                    + @"juEVWNNPxge8ux2Vr11dq+rzfIatQ2B8UKP2ARxsLu2hyCjT3o1v8p/fiDrlo0UgZOHRpgsy2HytAnpn"
                    + @"VCZKLN3N4NvYZscWO6l375EgegSCM9OHexf8ZmNgjWhGu3ROfcYSvdoHNso2CrbirX3o+Hphu5rcL31x"
                    + @"87fkNp0DD9mJQUKM93BOuxk6Xln5L1a37/OrSQWS0QV4UG34Co65daLwZqX/oZSC70wMZ8bg54z3BsU9"
                    + @"EgTGw1kgyplfOf0q71gCqtsS2AGNelaoXjbK5ls+MF61dFPnE6En4lHRI6hFOv142regLZsZQzUC6d1p"
                    + @"hWqo8nMj2r9Z8PYuYXEylPC+ismH5FMdvIgMGwTlKbuanuknAdRbv5NBIezyvREEOz3S3YtZ+23ctbvl"
                    + @"P+cWJ0/TbAloFPF1OWPYfGD+Gun8StlqYx44IXpbhpqzo5/b6ILEDQmAlBr2QdyzrnCHX6sKVWx6SCcF"
                    + @"5fiWjwr0dgdMt3LB0cSrni+9wYeEVjv0KJwX8l4IIurnINDSFmz7xvPVs+deQr9bhoyJIXXSMWw+ML4x"
                    + @"b2Hr9lmn4hd2bAtqyfErjw8tTl1ZkXOZjGnB1wb3mJ5BRSL/1twHKhMXt6l8Uw2g8pmiz8H4NZIZpx7+"
                    + @"5fnnSW/cT3scJImO2G3QBNy5rr9aIHiQBP0ddo9AjcQ6bo1ce9z0736F8cG12T42H88o2ML2nX5VIkF7"
                    + @"XnCleJVOGXEiIbZzOyr4Wbbp16WfVhdcKuQdTJzelMPXZcfWKx7QZYxqCRbgARKvXOxfkppS8uhV/BVJ"
                    + @"e0Bl9oAJkoTFjTsnnKggcPc+m/VOo2qB/OP6Ct98vOmZIK0E2O6itMr0yGZVIFR6zdsiC9PWNe1CxzYI"
                    + @"P9qDXly7tnmPoETM12eFN+ZA0iO3FGpyfGFjVF0QJIOrMoMqMxoutZEOAIIqAEHVzJA54V9ZRv2loGEo"
                    + @"PCCawY6BFdhJDUxh2036ug8MlDYGLLJUtLxtR7RJPaMkLaZ5Z2i1LKpOwS9LX970KGpOR83JkaasFdrs"
                    + @"gPLU6dWSFW3/CloCHrBG3/LZJGgPYBwOF9SdbpYizumkIMvfs9BBNDaeUCOLKvYifZrgtGJBbfr8ElFE"
                    + @"rRy1Kkd9z4d6R431JOLddc1tVQhPKebV74uoV/LrNqGz8bOPJ2PrhBvHicq4YMOk6LOsOKJA5euimuWL"
                    + @"qjJnVYuXNe/2KdC3/pJtDM/oCq5OC23cIdBuj6xXzWlLQ0eXHfiy1Ome+NhpgvKDowHGNczcXPBmJqpN"
                    + @"5LXL55ekLymWjMnXo3hjeEZXVHlKwNmtPJ1CYFIjffLm4zKInIP3Ll+NJ+OD9bog14LbuXFP2NEsVLIx"
                    + @"yiCfVyoSmlQRRuUYMEAdwzO6FhmyeYbMwGaFX5Ni1om0jmtN4FuTrq8fAIMtpc2UC8IVtvf0XRG+nIx0"
                    + @"KVEd+T51jQGDNYZndAnPqKKLEucYMpBe8oTpRTI0sJM7yJMt44L1QxgGhXHgaizjHO5z3og9mIn08eMl"
                    + @"7jE8o2tWs2JxYSqvMnGpYffn5i/hdKRRcpL8MqkyLpi97zYxRcgwAw5Sm9IjXeZP0JGEgKp06BSBDZB8"
                    + @"/gZU8HQMz+gKqM+fWyV+qCrr6CcFHtAXBHY4GzN1YJhyYIqCjph0esNQCLo+YT/r7r84u1wEbKA3Yn5G"
                    + @"JYCB9uDpGJ7RFdPwGNKl5hp2s5bPIBUPkfmDxeNrUidTxgcbR2pu1q8tUqHjawI6siIaM8JLUyK1yqCG"
                    + @"bZGapEUNmbE6SVRl+rzanNjWrRGNudOrklBTwpIjKTeoy5h2uIbIZNJMvgF6zyqM8WTCYCO4p+SG7sFy"
                    + @"JTqxRtAhgxQXXJS6oEY1/UwOqk9DtWKeURFcL59TkR5YnQEhFB1a+9yVg07v12kY6s7Xl8kN10mWCYNh"
                    + @"txtK8uNXygVvJKKSRwQX1Ita1csrJEGm/KjOx2M6H4PyP6RBEdm0NaxB6V8mFhft+xr3kWaUJpOfIfId"
                    + @"6x+623+vZMJgjINMoKDnPfjRqZBDyag8LqJTKdSKo/+QtKQge3FFTlhZKr8yNVyXxa8WzzjxyFtdH7ow"
                    + @"bRsaAk0BzQBFxls/8P2MeyUTBuuDQmuYwk64MvMrHx8PPpGGCjciTdKac/tCa9KDdamLz6siGkR+/710"
                    + @"UXHK3ivPkT4ScgY4l3eCTMbGHjKLunO6SZMJg3X7JocUhG0bhc3HuvSra/cEVcgR+JghHhnjkClxVuH6"
                    + @"JYcSXrj4Shf+Gmgo2AjvVM5OkS9qkPH3fehjdrsVnITGzGAfMDrc2Ham971n3znu92oC71hG8Emx4FDS"
                    + @"luLtb1ws+NbWBb8ILmlzO33fZXbarL5vQtGAN8ky8eBhcbktw1DFkhtILid2kK9gAx72WHqHrr138+z7"
                    + @"gxe78S0n9ONgrWQ2x9kxN+Sxe+ehDLnPRKqZSZeJg/2dyD/B/t7kHxQM4/8Fj39V/tDIjzoAAAAASUVO"
                    + @"RK5CYII=";

            }
        }   
        
        static public string RedX
        {
            get
            {
                return ""
                + @"iVBORw0KGgoAAAANSUhEUgAAAEMAAAA + CAIAAAD / FDE7AAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8"
                + @"YQUAAAAJcEhZcwAADsMAAA7DAcdvqGQAABiUSURBVGhD3Xp7lBxXeed3b9Wtd/Vr3qPRjN6WhCVkMOAY"
                + @"NsDagcQ4JyRZAtjBIdkYDMlZ7MQkTgCvIeuNjYM5CdnN8l4g4YSHszGvhdjhYQdjCMIgOZIlo9dont09"
                + @"3V1d77q3bu1XMwNxyyNWCvkHfupT3V1Tde/93e/1+6pFiqKAnwrQ9feffPy0MskgTXkEMgIhgBeQZsBD"
                + @"4AmcgURCAN0MViCCoo+HzF+/6cKBY4EEKPAfCInjS3wJkSUAOZ7CP4nymBcyhLQLMSwCTgo5HvAMF5DK"
                + @"1AeRrg83iHPjBIcSIAnPdBybasiUS84YaRG9FWZ7DQ2kPOOdHh+e1kMFbLJ+24Uhw8F5THJh6iaszYtc"
                + @"CtlhXC0n0xgwBfmsskU0GeAECnBXCCYZ3jzLZMjsPeUfz8UAk16RWMTQcHQ/Bc0oTyl4SWm5J/N+XWPD"
                + @"OYFQFRV1rr+wpWIB1Fbvu1AEEODadKB5kCRRatkOMa3SLfopUgBGQAWRi5wLNS8UnNhuhUgUHAMM2soU"
                + @"awQvDpPcruOyzsUgE4iqYBBOy91jgOMiKaKU3/T2bPD1z5MdO+29/xEE9fyQNrh70Uw8XJOK2yNV/FpQ"
                + @"QEdpht60qIIJoSZK5z17SHvo69aDj5LDT2ZBNBdy2LNv2+tfB9e+LNGdPlBcV31tuEEMMMHYUHHXS1ND"
                + @"piExJJK5oFnpGX7XPcc+8fEt11/n/P5/B1YSyHKhaeWCLgKrkUEJej7gPAluvEIkyD7ElbOnyKe+yB74"
                + @"qn72+5ne6Q0nXk1CK9w5dWX6wMmHvfyye+8c+u1XJ1waigUbzTvABEOchDibATa0KbqrrEBqSA4fvfur"
                + @"977zClYx9LGTl18xc+ed4E4ovYt1LgAMbfR2BfoxEBHVLQZ5CL0WvO2NScdL2j0ly5lp5I4e6IChvQPa"
                + @"i99dGp6+gt1yG7z0BYuKidYcLQeyV4cbwAATzFTgxZpZwfkWi6hOiZFE8oGvnbnr9SNTM2o7MDiZi1dW"
                + @"rn7+M2//CwiHYBhD5SIgA1FYakyBFpklE/B78Lm/f/QjH95szxMBLGcWWBZ1CehSYHgXS+r8Mbe69abf"
                + @"nfi561qgjOSWnRawuAzbJ9ZHfAoGmGCmY6nQqFkwOOs1p10DDh373h/fOZoeHDGmpKJzaNpG2D21+N09"
                + @"Vzzvo5+2YHWDLgKil0VMMw2IyZOHv/1n99iPfuMZ1UbfdFSVUpVImguZ8iItMM7RE0+ykY/+T7jswFzA"
                + @"pjQXvb9LxYpFd5RZ4lwMMPGAV5dWYHQ0xGE5ztuUN94gv/+lbGg/pVRBpyZESqwAIsuyPM8nP3sc0r5o"
                + @"9OeANkSlIhzQoUe6Nb/e1GPQ5BD6U5almmuCQ7rwBEuGHWUY5tP3v5d84JOaF8itQycmTPeka26VWjpP"
                + @"jq0Ym57VlLKfzTeSJrn/tKZppmni7OtLPD8GmHARscIoGA3CvmsL+IU3fDP+xt7Nbt5lONbacHg9ckAy"
                + @"JaXUafzd+4OhZw5jDtJxFzE55Um1jkXJwTM8Xio6rtuwC5aGomezOhHaoUPdj/zv7Oi3CuILTRq54nC2"
                + @"rMiZoYkTx58Y2j6mBZHWJ0cVuu+Pbwmf+0rGGJJZWx7OiEfcTcTamadigCsTbJZR3DzXTvkb3xD0Hr6U"
                + @"ak2/3BK8GTms0cbPqqriHAo9OH/Nq4aPnOzrAOj+PvhVx8BYQwmAs0bmuLJJgpkQmqmpRTLtOw8nH/xQ"
                + @"8bkvucttpap1XSWhikHsmWF64oknRndc1o5zP+/P5yv7fu8P0xffgNb4IY212dewduYcDNhE8ihjFu5m"
                + @"9aY/zA59KN5bkFat0tsV1Jtrl60dVzel3JU4b49olVNH5re+8z3ta1+pEaXCQbCAAPES3qA1rBepBp6O"
                + @"CacH3z7e+r0bCSuYSVEqFGUBhJwZquk4fntBVySza158qrO4+823sFfc5EPNLRe1jh+uc23qp2PAJpRh"
                + @"2SnhLS4uLbWDICg9ylgt9k8ZC4HD4Z9GtG1H26e37jZnb7tx+PMfQVnRwbzqY64E3aj4GnADw1aMotc9"
                + @"9I35W95cD5vUSdsjxYKa0Th3ueFKpcn9bl+dHGrA7OM9r7vvN/+AvfxNHaTxg9lwXsTq7pVYP/s0DNgE"
                + @"En7GUGfOJrDZX3rldeapw3q1Nm+7Yz+gsXZcH5KQWImGefWIN79t91j324drr77O/P17MtkoqNClGhGB"
                + @"1hmFPtz/QPS+96+cOTLxzKFexgORG4pdLQyWo1DFZJvHtQnj8cfsmtp84VUTb/tLSRyKtVPjgBbELCYl"
                + @"zrUWpT8CA3/2Mm+GF8VmMxPV8U98srrrV48phQnrroVYI7A2Osb9sKRNQ+yd2L3wvbNs5xR86otw060a"
                + @"bbG8rMEKxKNyGf7poeh9/6v1xDemnrtpIRcko5O8OlrUsXis4BU0dyjoYtm3nPTZPz/xR396BkSMd6NZ"
                + @"k/UEszZvOf0qfriYczBgkzILd9A/a21BtQwqTgBv/K34u/fx4WeeMxYywWOFm22ynNpi2twOx0RTg3AH"
                + @"r2u92ruPeS5uUt998MHeu94TLhwxt9uxnllJw2EO41roZxmRiq1IJU3SvnH6yeQlrxi/+R6YnPHUbBl6"
                + @"EzDsLlMYW59rLeWsTY1mxGSztpKnYtC7MNjR0SkKUqnjrnAp55ZOPn50xw0v7b/i2cpiAJxkBqZpVcsZ"
                + @"i/LEycvMKFEKos4kJJdpmoqML116YP9/vRmWlmZvvzdfXrK2j2hJUvfyXrSibNvX79N6nEhtccXqzbib"
                + @"4aGlv3nJldff9haksZIBMypokiLo24YJ6gYrPh+exkQrtR2WPVNZFXpCgufPnv2w+5I74cB4XWHhkDIv"
                + @"Ez2EGXuiJ3pFXhpHIbQU4bh/HLdMLGXa8PP2+Csr/LFjYzU3HGKp720vLFE35073pqd3CzXOkjlIo+U2"
                + @"N0e2T977LpjeDsxq9uNKrVFufhrrKBPJv5kJljSlZMJlWfgsVYUctxy6rEUPfdt98S3Lz7WMImJVCxSt"
                + @"v+JbllPeLsvEohLUuKX1iSzsSG0rWT/yJzXLGB8NGPej/igYvg6VFdGPQzmh5d3OSGY/lqmX3fUOuPLq"
                + @"VWfAroRhw4XIeKIx9CesUxeKQSZlDS3bhtIY2JdmGeYOvaxNSkbicPGf8+e/NtuhTubYLarHlWQcqng7"
                + @"gmIbswq8HY92IsqQxeZJkjjHRZGc0DxOsVU0sLdlfG55dqY6deJMeMnd74aff6EnDJnmVc0tN6PshGWO"
                + @"YokgqYuwyWBqQ1VVYHtd4IDYoxiaoehmjiHQRI4mTOyvHfzY5EJlUcqVZm+XNYweha/SGqsJTeAKoMDX"
                + @"IsVYSIROPJUvh14RJJVcIQU4PvR12dGS7Zt3npr1pn79BnjRC/upSlSLWe6aK+VRhvHGyi+rtC4Y5zKh"
                + @"OCPmSsDmsxxpfbAhMEKoJ7pa3yMf/YArxv2t095hTJi47JI2MpFlmKCCLV98rBbIwovj2FLN0XpFNzVQ"
                + @"bNcpuMRj1wtm53v2FS+yf+dNy3le0csQx8639FOc12RUVwmaOUUNexEYYLL60AMw5UmeQSYViR132bX4"
                + @"qig9NjOTxOk4O9nDH9rSsha2NDBTYYgjAbyrNMsab7QQZzbXiC+TNMf8Q3OSBX6HB7xhRyeWdldmHucw"
                + @"+c57YqtGTexkhZFjTkxEnhZlpKx6e4FFZoPG8EdggImPsYiuTQrUh0Qtm0ZcG+YwDi2h8sKFwsCEYkuo"
                + @"5p/6oz1jl2DCxUyFIb52exknpaORvJVUtaGGPawIKvOCGia2JJzRqKGpSz4/1b3mvk/7Dup+pUoxi4UY"
                + @"ZhpTGOYXtCcg/whiDhsVjR+BwYg/HzgXJI7UQoUqhj92ewUThRKxO976/Qc+s5mEZt3wK/WUODAXjNhD"
                + @"Huuv3ziI6sLhI1dePXLD7SOXXhExTGKtcW0MUurZkQW4cxhjVADJBXcz1JiYV9ZvvBAod9xxx/rH8yNO"
                + @"UtXATITxmNME1TxglGOxVbdvr1uVBJszLxG4mapq1e0obZHyAcgGSEZr5lePGUzoVz2LiaqjunMkc3Uw"
                + @"pKrklGYSW15VUZmi05JXmXYuHIMRfx6EFMWewqDQC6HIrDwlQc30aMte5TkvWFGqpKg6whQ+6ttiTvdW"
                + @"b9oAcZsOP38r+/zHF37jN4D20Rumcv27sAwS87UCVFdyXRGqUpQ1LWRYpy8CF8TEMhkmE8wumHGJo8ZY"
                + @"glGf2KqVdE4efKTnLeuuoVQqRSb8Fc81nPXbnoaRqeGl2dN0whpenH3sRS8jUbujpZekJnprjt6Ejmuq"
                + @"ZU1LsaLwUjZcDC6ICU7BcILSGIoPNNHQkfICW8Q/vyv4zMcatJUZfq4ktlUlbT6Zb/hgrUQvOpFWK2Ft"
                + @"iwb6ZdncQ9e9sBEuWKIh1aINWbM0fulRRZJRzvF9/bYLwwUxkelq8admkGBElo8mzWQpfvQf4POfnWye"
                + @"3jKs9/OV5bDtum5Fc1l43hV0vE5t+yWkp/WzrDstf1aVTzzvF6B5zBJBDXKBjT+mX6y1uklBRYdbv+3C"
                + @"cGFM1ASLJhQYhroJ4GJ0f+Ur8YffX2Sy2hiTig6KIXOaZZleNdrFxokLQUb2Vo+GRdE/PpzXyUjU7I9c"
                + @"Wj3+2pfDI4/pzdZw+Uxv9aE9vqlqgpnsYnBBTEBBFSPQuywVDDTK0dn0i1/OP/Ol/sh0XJ+c62WONdKw"
                + @"693eSmbIjoE7uzFmzo62MTNo/csDmCP60qX7ZGtxFz81e9f/gEcO6oLrIMMoKReFcXgxQhgxWE8w9HiR"
                + @"Mk6NslwzHE2qEGKd5oFuUA8sN4X8WPu1N9qPzy7sHI9oMqG4TihJJJhhEo3mIlNlcZK0to1tgTMdcJRe"
                + @"nS+vdGfIJiV2eC1utVooWAzLDIKg4rg60+bOzE4WXb8ypl//Gvv6/5zAsFE+0YeoLCbLOtgKWGlKMSVo"
                + @"BFBsgB9AfYOkMlhPUNJqBPM5lukgxCacYrFHGYtvWg6JA7o3O/uGW+uZf4wEl1hThUQRSzVFVSwtILzD"
                + @"w4RwnLKmqF1RqO0inO+2q2xidMzuiTbENdfGDlDXdRREYRRlacY0za64qSa4ZO3vnam0Um3fpZmjLIho"
                + @"iOmohWlSZhpcEqMQpVxkCXOs8iH50zDABMUsKkh8J2grkRuGg+mKK8CyUmkbarj8gfcqf/85aWTq9Ca3"
                + @"R2xF5UkmNVLYak+GYR4ppqKYarrUHc0a6q9es7xjZusRX+tHh7Xu9mo18EKBtRWbGcZUFdOfxK5UNXQ1"
                + @"p/2M682e8/gs7bSVZ81kDvYLREtReTJQFCgy9BZNV6imCbpxeh6IE6lKXsSlnEURr5cWRM+L8IvEkE6T"
                + @"D3+MfPy+ocvGfUg3Z2ZAsEpqeZ6HeRbwQMn5CNOHVUNLREU4S5Ua3Py6iTveCjsORIvZiDPU6jRBoQY2"
                + @"z1ykYYR+Zds2CoNe4JuhZht2fcdwViwv/O1H+F99dKS/rJEUVaBg5ctLemncw6qDHLIfyLxzMGCTHFNh"
                + @"qToKpZQbKEcy7D/KRoGl9ODBxVvfMqaEp4eEbbrmbKDVKpCKRIVY5STPGrniFIbaF96yB5XNw3/7rp4+"
                + @"oRRW8UtXsjxh/+db6bCj43pt3KAi8gOZ56VmpNiE4SqsGm42dpZDYFaN5UcOJUdO1/Y/gw2NxgQ6kOi6"
                + @"ZqOvobLOCZpzA986hwlqHYF+rqMj0pJGzkuJJbNw4Tv+m+4Y7y8mOxws7zp1l0XUoEqUSlLVuJIbIneJ"
                + @"DUHe66e+bjhvfzPddZmV1TCZHgal8awpa3SX/M6pU90ncylNphuqVmBfjTOi4CqKzpBlza+YONxkpeUo"
                + @"vOs7C571xGny7AOaiQIJixjTSompYQ4qpcxG/jXARMZcYTo6ImaI0hqlLVNYmOvd86fLD//D2OWbujIb"
                + @"06djX8ohTUu9QmjMNSIRMyFNavc7wXKjtuXl1/Z+7dWVqI6zeipMYyPMdLp/m25NpbPf7HY62AXU3Sqm"
                + @"J4x+SrAKpQW6UBg7qHdE0WmujE2ON+ruqYe/Znqe6lrm5omCWEiIYQNEqZ/5Olt/LPpUDMSJougqLZsr"
                + @"vyh/+S1V9umTX/mbvx772APbfu3yb4pZN5BRJ2TUbISkXUehhE0Z8DTlvGweF3LOt21WfvNVI1DtJEmq"
                + @"Y5sJ6nKh9vUO6Mf/00unb/j10c2Tvb4X+j5PMwwYFZtnoBPzPts5ebKuxEvBJWK4mpFF3mxcvqn3iU8E"
                + @"n74P/uVJdBINwz5Fxy80E4vzBjjniUQKVElRs/cLWiHq0qngLTfSg/+YTO5TFAWzDV6CIS5XH2/iGUut"
                + @"e1nbocGZ7uKOeMIb26P/3ftUNn4+MX4UYM93/hnufnPz2LfY1Iw+tKnTa2rVvN62E4kNKjEw32c8yZPY"
                + @"pkUN5Z0YeqSdjI4Zf3mbf/nPeFDLuZzhFdjop7RBJjn4PIggH2MueJ0T7/xv/Ov37x5RPO6u/QyEFyMT"
                + @"POJnrAkChJBxworN6swjhx+/4sv30cpesNCv1sc7FwnEhm/2zvq335l+4TOiAuPPfU77dMuo2rHEEoAt"
                + @"NjVzIrHVkjylhZ3zzpA90lGWe2LzvW+FZzwblE2tQoxY/z/vwjZXMxzNwBTehfs/3fryl7A7zaiB1jjn"
                + @"AXPZ4xLi622RBpvJxPLB03ve+65TEztAcbLz0UAwT4Lbqe11/+Tu4D9cPo5hfPDJijEaFDGnPCFJrwj6"
                + @"SiZNBSPBzJXAUZOk31N6U163c8Pt8v6vgslXn1ptgEEmWEswWoAI2V6575MHTDrRqC8mpdHQDog1v0JW"
                + @"iJKKlU+4Q/BP88vX/1L0s7+4PR/CaryC+3EedBS7aPNGBt3q6JYPfnDlRS/p5UydX1KTrJKTOqFGIWMZ"
                + @"B2XriG2XERtkzM+thJNNtaTT5n4PixuG8vpwgxg860DGcZiMYHY8ftxwqOetVBrjSACdCoGXrDHBI342"
                + @"E7VYTtOfObD/HW8hqQJ9NcKuIkeBsTEagaoNs2bYqudYqrfV7/6rpWuvpliQAuLEiiutMcUyKI3z1M+z"
                + @"hIDeiZyxMSc2jiwsDn3y7fqvXGVFtLM+2LkYYILZkKayQaop6Eo3Ahb3UTqWSrgE2gSvWeOAXznnwSnp"
                + @"uZP6X78dwJ4M7KxS6vFJZePcUkKCFotqXV8oeiiYCa/tvvUd3utf0VKNbpBDK0K1apPSk3NUS6g1pIBZ"
                + @"r8tscuNr4MUvE6PTQIvz/XA+wMSDyDEoxmUAmlsfWVQze6KWNJulIz0FSANbkSRJoHZJ7dbfmXMmwgC5"
                + @"Q6hAZ35htcM4D1wMRcFys1Brrb5P0HjKMP3tt7m/fI2/bbqZZGk/UiQ1mYZdNka/kucBKN61V+/+L7ex"
                + @"oC6hMmsY1fM476BN8B9eF6H6NGHP/rNZ36hZJE5W46IE0sDL1gyCZLb8ynX5VS+YAi11zBMO1HOYmBiV"
                + @"mMrPg0ye7leMWGETK7ANhabbXzQKPXfGX/+a0atekDYqYflAvSxTKL1pxkcXIu9Vz99y8+tIPEQ1G2Xk"
                + @"tKAot9eHG8RgFhZpDyVK+X92BDz4lVPvuducPTi+qxH44zihTwJp4Aykt+DVlcamS58D7/7Q+o0/HjD+"
                + @"UhDWtw4u3nTzuNo6szked4eMfzxz+N4P7DqwX986XbaQuWSKrhQgk4KaG+THAZuUJTfLGyiI8NNlB4Z/"
                + @"8aXepi1HD552WJz7S04QTPWMqUO8elzyvQfgbW9Yv+3Hht/rWdjFb5+Y+OxfHK47W46q3//67Nm3vmbf"
                + @"lVfoMxgb5SJ/uN9rfvF0DNikC3EFO5SQgY5qTUB/gX/hC53/+2B44mugqXrBrA6t2tP0mmvht15+cnJy"
                + @"Gya7fx8I2U/CCouhN3rsKH/jPcrz9s3+wS9vcfaXNCjF7qQoFBV1BS4WnWujijLAJIVYRxUv1R5KSZs5"
                + @"5c8fEZyZg/mHm4eO4Xjuzp3pru2waw/RxgDUp/5e/uOBd7nApTZQxmGQN1tAHHCnwMoywQUlqoKJqBTA"
                + @"BLUtrnejDn8wTsK+sK0+6i6sFQJKSUAhQ/PkHLw+WGZiKC3A2ZQJDMpmCqMX8ZvTjwIP+8wWK2FDswPo"
                + @"zLr2COgjmAUnUY2hAC41PC4JZS12soyqF8Ak4NxRu6s/72EiwnScGLCCNX8FqkNlXBYJmGG8qkYlxCEM"
                + @"/TtZRfiguDhk4nNWU5Yzb1irawnkq/IK10cx0LGeSYnyr+zhN4qUQSZlDgSeY2+DfU2paMXqf/Arb0Sz"
                + @"90LXsktCWSKKSG1ULu4R9PmRQGjk5ciJhmVJkFJoFH3LwuYYgUkfcklUoqKyXyW2EZHB3NVBZwTQuapy"
                + @"KCgPqSAg7QyaMGtB30VLZV7TFsfqarNh/ms2+bHho3zHRRbAojwXCWi8MHMXyg3FF8NevHyAgQ1KOacf"
                + @"bfw8bdAmP8kYsMlPNH5amAD8PzSx5BKGkX4wAAAAAElFTkSuQmCC";
            }
        }
    
        static public string Folder
        {
            get
            {
                return  @""
                + @"iVBORw0KGgoAAAANSUhEUgAAAD8AAABACAYAAACtK6/LAAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8"
                + @"YQUAAAAJcEhZcwAAFiUAABYlAUlSJPAAAAnLSURBVHhe7VtbbBTXGf7mtvaCvbZxgktQghyiNmpSqS0V"
                + @"UZW+AIEgqkpJH6JGVGpRKzVqqUqiVk0JSiGxTZCaRinXFAdo+pSX8FykPqRqaVVVAlqogqo0iOAbAeFL"
                + @"jL07l9PvP3NmGC+7NhhszLqf/e2eOXPmzHz//5//nNmdtYIwVDBwbBu+78N2HFNzg1AKjjlGOouiSJfn"
                + @"OiaID4IAFt/l4h3XjStvAC6FyzH6eMu6qWPvJFLxFmyEYYBiaZwCWKaQqSBCBeL1XC5H0WKE1JZzHpYf"
                + @"BkoxSi9/chnHjv0BR4++h4ufDKA4XpTdcatysFrpAFe6RWvrPXjyyfV49tmNWLx4MWvisE+MM2fNUQoC"
                + @"de7cefXCT36qWgqtKufmVH2do1wbyrFc5QphyLLU2bajLMdStsM2QrbN19WrH/1wi7pwoV9JNDF3KA4F"
                + @"FZKyPRdplUqBOvreUWx98RcYOP8RHrqvDZ97YAnCUommsbWBEv8nHjTjhP5ViGwLH37cg55Lg8g1tuLF"
                + @"l7bie9/fhPr6ergc+4rJcK563hoeHFWvv/4r7H7zDXijQ9ixZTO+uLQNLse/SlRfB9lhIWRY+5whzlzo"
                + @"xa+7D6P3aoAvrFiBzp1d+Nrjj+uwt7h/rsIe59geGRlBFPhoytfj4Qfux4OLFqGdvL+5uSKXtjRhyaIC"
                + @"ljU14qHGAtZT8DPr1yFnBzhz+iTe7u7GR+fOaa/bNIBNA8w2Zdoup80oNWlIwxrou6xe29mJIwcPYIlr"
                + @"4a1XXsYjhQbYYQlBFJpmEyEREZJeRGHcGOHwuMzBv23/AfzxxBnUNzVh5WOPob29PQ57clbBa5MZK4GO"
                + @"U76sWr0KTz/1NI3ARMU/q7/vktpF8b87+Fu0Mcvte3UHHm5uhOePcVBLxq8AxY6ZAh1OExY74eQILGjA"
                + @"X/99Fh2HDuHUlSEwoZjGdx7JrLNwYR7f3bQJW1/ahpbmFli9/RfVri6K7z6Iz3gO9r9C8QznXDAORcaH"
                + @"Ca6VdCJUDr0uU5pCiXO77dVhlEuGv3xwFu/+6X30DwzA51DKeqAcMxkPIli8qyddhvzw2Bj6Rz5FrqER"
                + @"Ozo68NwPnoPVM9CvdnZ1UXw3lngM+x3b8WiBng9KXLD4uiMNnf2yBshCBMYifTYZHBvF4OAgt+QCRGRy"
                + @"nAwBUySqJ9Tbg5DnCyw6h+//6RvArt+/i4tFH9/45lPYt3efiO9TOzsp/u1utDEhHKD4RwoFeCFDXmVX"
                + @"edXFW5bDPfG+kNEgucLh5C/3CFnv6rJRn9TPpAEiOiRyPJT8AFcdFxuefwG9Y+NYs/YJ7N+3n3vlKiR8"
                + @"+W7bHiynDsrLkXWw6heQecNsOcO6PFDHY3Ie6cLmMtfL1cHmHG9rA9jsM2alctJmZuhxtslB/hq8hXra"
                + @"dXiNMiSikPlqoKdHdXbtxJFDh9Fan8PWH2/GssICBMVxuWOJTahR3fN6YIkRGWJxK77q8vULnKm2bzcU"
                + @"Z6QSh3C+pQUbf/ZzDDM/rXliDXbv3gPrIsV3UPyhw0dg+0W0MiMWh0bg8PrHZZoynVSDiNW69VYMGf1i"
                + @"gPjY6j3Inqn6vxUkg9HnWQoNHi4VI4xR/Oq1a7Fnzx7YJd59+g4TA3mVY7VvcJhTl8IohZeoYgLZUzmL"
                + @"Qp5gnCqEUtbb9HyR/TB+qpPHzhT1ddlKC5c1ycCIDwaBhsx8Yhbr44Fe1dXJRQ7DXo1exVc+uxxfal/G"
                + @"qA0R8uBrMEcaUJsBPZxppjuVdz3V0LPyYubZ2YbFXOYyiUvW/29vD45/8CFGOB2vWUfP797LbN/fp7o6"
                + @"OvEOFyf3WBFee34LVi5dAlUcQ+heU3VNrAgkzLaUZQWXlZcsKiphsn23G7yt1NaPmOl7P72KjTs60B9E"
                + @"WL1unRYfZ/vYR8gza7fdey/qmKkbmLGbc/Upm+omstkw2S6UsYkzQXl9pXYzynweDfkFWEhd97W1mZVI"
                + @"7DVxAre5YVwpC3/5BCe9MaDh3AqUehkRTBMpbamTfek2+8vs13WzTAay1hLR+/r+QoepaCVYptx4SpJa"
                + @"3y/B4fpePpNzuEcsJe2rMYG2orQnpwxruYjZolwKx73DJbY4U1+ZVGvG+tIa+TxLN8gO8CqQFnOdGixk"
                + @"3ZHYRWDEE6yQe+8E+lZU3g1lmshSlqUJdR17mms0GlMk+uRVR6veTFvF01S6rVvFAqdEYqW5xClgJxEu"
                + @"+mgsUtSyMokNwtjgruRkEL0pkgWK4AYMl6L8hHOFU0GLTxsmBVGe8XxNISNrgudrEWkkULSmVBoDxAnP"
                + @"IFueD5jo+ax1agTiZE2K0pRKI7Dmw/46ZDw7/8RnUPPis+FezjLxmZioAYjALNLtdMzrtWs13t3QKqj4"
                + @"OlXGCvQ8N1MDCLLlGoERW65wnie8ckfTSnIzm46PGoZ89qLvbfUnMPoenn/6rs60qGH8f56fV8hEdM2L"
                + @"T1Jaxbs6PcsZxHVmT6a+VqE9L3LjZSCTnbwndbLzLkeqReszmoxjKd6U0mYRq+R5Gr5PirTbMs4UKp1L"
                + @"eJNI5BKZMZ90ZsRrA1RD9uSVeLtR6RxZTg/yrc61kEgY76sJZDWVkys87kkRL3Li0t2Pcg3ptpE8/+Z5"
                + @"gbGC+Yo68X42CmoZ8fcTHPPyJt/TShDE5dpHrFOe1+LKx4YTWnDksVJJ9BEtI1kiYgaoRImWNJOUU/Zl"
                + @"yZdpM9tPpXMJs20mUj6XF5fKk3byrKArX1XLPm7LzZttuR4cx4OrHMifFdEe/HMsV/9upiJDeVeTsKx9"
                + @"FE6D2eMrnSPLbNsMwxBh6JMsB/KARPydvDLXbysxj2MjcCwMlkoY4iovbFmE8YUNCAvNt4FNFepmh0FD"
                + @"Af6CRiiWh2kMJQ9GUq/ricPp6MHxUB3qfguv/nIbwqEr+Oqjn8eXly9Hno1UUHmhQ3NJHOny1Eji8GYg"
                + @"fd9o/5NAluuMopARffbceRw7+U/4jPRvffs7eOM3b8LyA6VOnDyBLVs24/ifj7MZ4JE5nluGXYKbvfw7"
                + @"jeR6ExPKtjwf2P5gO/buPYBVa1bDKpVk5If4+z/+hu3bX8bpf53m+NCf7+jfycnhsZPjbqZ85mYCeEq5"
                + @"j5wOJJmllz4N8Lx6DmMXSS/yK7COjk5s2PB1bQyrKI8qMTBsruWHBodx6tRpDF8Z4yQgh/q6Ax0BfNEf"
                + @"b900pin+VoTLsTyt67jwvBy3ucH/lStXoLm5WU8D8uMoqxiEyrIielTpDC+ZUX6GIRbTdom7ugXcCfGE"
                + @"1pvpg1rEofpyRBsToCW/f5NIFiYLnuyDSQmSB5TuNmSvuVyVeThNgvt6wbWOzI1N7PX5hAm/otaf35vy"
                + @"ZJABMK3cdwdQPeyB/wHnJW3xe5R+twAAAABJRU5ErkJggg==";

            }
        }
    
        static public string Afile
        {
            get
            {
                return  @""
                + @"iVBORw0KGgoAAAANSUhEUgAAADcAAABGCAYAAABopQwiAAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8"
                + @"YQUAAAAJcEhZcwAAFiUAABYlAUlSJPAAAA+TSURBVGhD1VsJlFTVmf7qvarq6gYaGmi6m15kCQ0IQWil"
                + @"jR5mXPDISVzGSWLCIgyiA44LRGhkkJgocyacSXKCkaMkIiTiCtGYEyLrjCfOOCICgVZiN4uoLKJg6Iam"
                + @"t6p6VfP9/32vq6q7ixAndle+6r/urfvu8n93+e9/33vtizpOHETcp0EKfPLF5JSwi6FauQ131FD0diOE"
                + @"oZBIcMnF9ZNOeykkl5L5azTOUhTzW0Jfuio+N5KVbw+55l33+SxRQjXwtPA5TsRVOY5YLAa/P8BojH8x"
                + @"+GxbCwgBLQwRF16jbuk2nEeZ/z/YhTGvQdGJv30+xERfTSMtZZtCLg7L8qG5sQmbN23Ets1b4LdsUpFM"
                + @"cThOzGRWgkmFWbE3ch4k7a8Dqderm0qzWrZmdJImRBV2fo8+vXHjzTdhzCVjEQgGWUQuGh1ILuySs9HY"
                + @"cBbz75uLl19cj9LCIliOA4u9ovrq6GkZwjSmzX1h5ARSt9TntcOO5neMI+Yw3hiOoKGlFVULF2Lu/fcj"
                + @"GMpiqpufkpiW/G5pbsZdd87C2ROf4O5p0xGIO7ARgyXTk0jWW+c1//48ufa/BallOkdSueSFZ1laWpIO"
                + @"njiBVS+uw8233IIFVVXwh0J6XRRVcm3WMuZDuLUF98yZhZbjx/Gv02egV7YfcCJCTwt0BiHnqSo5Usgl"
                + @"TZFUsESydWqPTsuZNEsmphRnHe+e/BQ/emYtLqusxPQZM9RGDCgaiMLSEiWnFkKL+RxKlPVywCkxiuOL"
                + @"IWa5isgIpRGfJ1JZW7r8EEikvXhRfnUQc9lEUoWmgyJ6Uhi3ZYRoD17bshX/9tD38cCCKqx68knU19Wz"
                + @"KlmfCiksszlKIrQ8LimHV0XkavdDtKBhc/WTfVmspBiYQQNLMGpYOU6f+gx7/rAHzc0tzKsjRxIxkmJo"
                + @"cb7aYiV9fvaIzXr8HJEA07g9MLNkT7WYYlgS8sXCkNOZxZCrSLcrGb1Rw4bhaxMnoqy4GNFIGH7bTzvB"
                + @"CSxKxTi0th1AMJCF5pYwx5DEsnrgHDmLNNMqCSldXzqMCXJGugKyp8n6ltBQpVLSvQgyzPH7OQjGqko/"
                + @"W9RXp2UrCVXv2ovXX/sf1Dc04eS5Jmx6awcWL38U837wA3xA62lzVGOGWbdANmyl5PWlG0qyRb1s2bJk"
                + @"2moek5dcgZraGsyfPx/z5s7D3l17cKD2ANat+xV276nGO/sP4fDhw1I7/0zPdITU0l4uBBdeLq4WVFaR"
                + @"MfOqhWb3fsms4rTl9qUhP2pXBw26CLdzf5s5858wtPQiDCoswaRrJ+LKivGoHDEKZSWlUgsCAXHNpCGp"
                + @"yEhH5ZLlfOgsvyedQYjJfisiE04nnTtVPcjIUUhOFOXIWejfPx9Tp03F7XfcjhHDhqK0oD9uuu5a3HXb"
                + @"ZMy7YybKBw9Sv9Ohx5K27S5DegW0w03vyy9OV7e3LBoUGRknGkaQqT39PgwpzEd5SSEC7AIhFhMhSVO4"
                + @"O0GdVQWPqJmqbfDWnLDVtRRzaC0DCNGFsQPcAvw2zrU2o76xQd0vMbsSahVijrodooMn3jdDw0shxlMj"
                + @"J0+exNGjR3H6zFkSasLe/bX4xfr1WLl2LT44dpRHIbpizGpLmClQ1TsS9KAjt3PnDtw5axZumz4d299+"
                + @"G3tqavGTp9bgha3/iZdffwv7DhyETxxW5nWisuH/bYCrK45+/frj76++ChMmTEDBgEIM6NsXl40eiRF0"
                + @"QEeWFSGfv2XqOpy6Enp91b6nvni48y0Z7HDvY64n8tCeWhg8eAjuue9ePLhkCUaPHIXhZaWY9fUbsXDG"
                + @"NCy+fSbGlJfriPm55vT4I2vOky5DsvKGgMaEnJh+1/x71wRms6COOdk9EMoOiT/GfHH0yO6FUSO/jJHD"
                + @"L0YomGWydSmZdEgo3ymSVDTkCHFGdWhJwLJoLeksh3nUC3Nri9NPkzWXmUjucMbVkzFQ9ysSiaCVB9Vw"
                + @"OAzOPTQz8fDpz7B246tY89vf4PS5s5pROkCsq8RFdGaaeroY0mp7IWRsvA9J6nDsr92PqZOn4KYbbsSW"
                + @"bdtQ/d57WLZ8Oda8+CKefull7Ni928xrwqespJaUbbNrwAbPNynV1EkGHT2SkwUpXkdubi6KeESXY0/A"
                + @"DqIgvxB5vfuhT6++uh7PV2lXQ22j8pDQk47E9Tw35pIxeOKJlVjx2Apccfl4jBw6GPfOnIV7Z8xgOB1j"
                + @"R4/SUWqzTN0JMyiEzB43TAO5Q6J5grSIPXvSYgYsZPN3cXZPXH9ZBb52xaXIzZZbZsyXMdayPSEvLTWd"
                + @"K8jsD57rKZfFbER5vPAFsnnKCHGd0bfkqGUCtwQN96Pr36S1Bw2Kl92FbAX+IBp4Ot/0X6/jlVe3oDWS"
                + @"gS6XdrTRO6F9ovc5FnJPyI/amgOomr8Q9/zLXLzx5tvYd/B9LH9yFX7+wvN4nI7zmzt3uVOS48wNXjZ5"
                + @"FVmDpq4uRMLUt4VUwmjnXTWw5L5IfX093nprB3bv3oW6utOoP3MaR499iLPn6hBFhPtgK6LifvFEICSF"
                + @"kCddjcTYCFJ/KbUkpSy58zW+shK/fuVl/Po3L2HS9degcuzFeHjRPPzzlFswm1J56VglJgT/lmCsJUej"
                + @"oKgIA4uLuc9xdOj9l+T3x6033YB//Ook5Obk6BSU07h4M4kx646x6wzepKQ+SYNJJ9885FCSGpednV4Y"
                + @"YwESkk3AZgEhJ5AbtxI1e56kmfRuR5saCX0sOQXonWY5zohz7A8gFsrGWdjYXnsI2/e/j1YSDgaDej0z"
                + @"9roLgyWul9xe+MVTT2Hl40+gZv9+fPjxJ1j70it4bM1a/GTVGux5d59OSSGmN4i6E21+VlKYBpY4wh9/"
                + @"fBzLli3DI0uXorq6GgdIcPOWjfjo+HEcP1mHU6dOMatZc970FHjbQ5dBiBFq7mUL8EKNd9REn+SNG1eB"
                + @"Da9uxG83bMDEa67BlZXj8b0HFuEbk67DrZOuQgV9T11n/HhrtLvQeVeaDpfvRNcLOSKYlYVh5cMxdmwF"
                + @"+vXNQ15OFsaXD8Xdk7+Ju6fcirKiQkScKNecucWgHcgRl4ftXQtPdQmTbyskxIsJlJzsddIlUe5jYmDk"
                + @"aYk8r8sOBdEjJ6QHWVlrNg+ypnhXk0qGp7qL5F1b4Kom/e7elNWB0D1O3mKQWwoOC31w7CPUvn8QDo85"
                + @"tu3X9ZbZFtMbN0NYR66eLtfvt27Fto2v4ggt56d1Z7Hh92/i0bXr8eM1L6D28EfaI3KXxRFryXi7/uoa"
                + @"tPVpgoQk6eMtii4XSXX14zAANTU1WLRgAZbQiOygj7m3eh+eX/8Kdr1bi3cPHsGHR4/rcwQxKnpzVmrg"
                + @"6GnY5ZBWRZFEmOxMmG/DUl4zwcUXj8a/L/sRljy0FJdeMh5fHjYSc6ZMxcRx43DliC+hYvRorksWY17z"
                + @"NoFnft2u6jZ4hBimLBWJuzeIevfJw8RJ12PyjNswZMggFBfk46tXX4Wqu+bgu/PmomRAgfaOkEne5zIG"
                + @"KTp5JIWcxmOI+hw0NJ1Ba7SJo9SMCOP9e2SjsHcuM7Gw/mUaMXf2pDFwavTFAvqZIWhb5hWjYAAR+pJH"
                + @"eM47WncGEfaMvhYhD9HFWiZ9MgGqRyf9rtOytaUFB/b9EdW7/4DPaDk/a2zEG/v2YeUL6/DTp5/BoSNH"
                + @"lZS+HSdvzQknTzIGHdkpuerqvZg/7ztYNL+K1nIn3qs5gLXPrcNr/7sd//32Lhw6/KGOmiCT9jhRRSil"
                + @"04kaxzF48CBMmTwZ3/7Wt1FWWoqBhUW44vLLUVpSjAE8tJbwECvvoajFJDJrUqYHvS0L+fkFmDZ7Nubc"
                + @"eze3hXKUDeyHqbdMwg8fnIcVSxdh1LAhcKKOvoui92R1l3Qlgyh62nhboDfXEHciaHHCCEfCiIZbYdNR"
                + @"LujTG0UUv5dbsqrItmC8Ay89E2HIUcG4zYOonyNDi+mjH8kvhJujCLfoMyzN05kYgpkJdZybm5tx5PBh"
                + @"fHToAzQ2NKOZfGpOfIxnN2/F0xs24cSfTrtbgA5y9+BztKvk5BHWQ4sW48GqB7Brxx788eD7ePz5Z/Hc"
                + @"lq345e824Z39B7jWxG2W14q/+MOqzgmSSREvXTJcIHRa9urVCxcNHYLBlL55ecgNhTAofwD68vjTjwan"
                + @"T04OHWe5IUtfxliUJMlcKLkhJLX4u0vwvUceRsWlFRgxdChmT7sN3//O/Vi6oAqjhw9XQyOPryIM1Ryp"
                + @"kckwpKjEs6daSkZ75vZGMDtEnXkwjTnIoxs2bng5KkYMR4+sYJvDrJ4KvRQVpmUWRXf+6peQcyF2L+YS"
                + @"NRe4r8Wj8FPaUl2CCZhKUqW7QGLtkETOFZ1usq6S5TxK++T/Dox0L7nk1k3MJWdcKT9/WjRNvjiTHe51"
                + @"MblsvBLvsZXcKJLp2Ca8JveXRMTYxDjS6SR+XpF7ogmJcWl0lBjbies9HSceYZ3yjjO1Fs+JcXk5r83P"
                + @"pG5KTn9SuQAzSui3s2jyc3ghAH8ghEAoO0X8XI/+LObhWrSDWbBEAiIBxtlB6SSQTuwOYgdt+IN+CnXg"
                + @"8Uva82eF2HY22w3BDgUQEB1s+RcXqk1iwsSWF7dJVqD/NCG3DCx6KK0N5zBn9p3Yt2snrq4cj6B4LLGo"
                + @"bIaucWQ3SE+oeD1kQtNjkikxOdojvYH1KjVwq1SwaRWvWn2RnBXJW+qnzjRh+8538M1rJ+DWf7gBD694"
                + @"DOFAEKuffR79CgoT5MRoxKIRLF36MH65+inOswgaGxvQJ7cXgpwKQrBNCbdxTXKRHO8Mbsn0cBlpNYwm"
                + @"qhPd3NVD2HQL5SonJ6emhV65ebjjGzfjK5eNxSNCjrNo9TPPIZ8nG0OO2WUowy2tOFtXh5OffsJz3XY8"
                + @"uXIlrv27CbhyzCiYt79Mo8ZXMUh5dYMM03FUcukuJtFuc8c1kF9CjAQ5M+RjxzltWY88YovwCBan3rk9"
                + @"bAR7BvEfP1uFJuZf/exziZGTagSmf3Trw5Ytm7F44QP4UlkZRhQXIqj/MSLNieFw1eGXbg8MTdMS0SsS"
                + @"64DO0gx4JWkuJkV1RuisEBHQ2Ag5i6Om2xeTHIThcJpue+MNDBwyFE+sXoMB3shpIamQWvv4M2b5sJOn"
                + @"8xXLH8WJI0dgtTbpxi7QdtzWPcvkrbe4WFle8/RIhuRIP3ICU5dAs+lPLaUit/mFStxqMTqwu40eTGez"
                + @"YkMcpxVXXzcR91UtRO+8vu3IMSa9Ig84GlubcezIMbQ2NQJci+K5GFB5LWGKeTBp7uj9hTB9laac1Etp"
                + @"M1iW91xeJqZbRgMxejEUDizEgOJiTUyZlp8H0qMXAtXxPFmTlUjOJqN93hakYEoGbYlt+fB/YlgFxrk6"
                + @"bGoAAAAASUVORK5CYII=";

            }
        }

        static public string BackButton
        {
              get
            {
                return @""
                + @"iVBORw0KGgoAAAANSUhEUgAAAGcAAABmCAYAAADWHY9cAAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8"
                + @"YQUAAAAJcEhZcwAAFiUAABYlAUlSJPAAAFCeSURBVHherb1Zs2XHdee3zp7OeOdbcwGFKswkAQIkQUqU"
                + @"ZEsOPdhhO+xwv/W36I6W+1Xfxy/uCEe4w3Z3a2qaoiRQxEigCNQ83ao7nXkPZ5/+/Vfuc3EBAnQZxazK"
                + @"u+fMNQ+ZufdpPXr0aGn/H6W2FjVhL7J0saTWftaWtdWcLuPacrZ5srQl97a4mtYta5ctyxZmccmJZcuW"
                + @"SWyLmLZqPUu3kVkSR9aKOEdbi3rB6YW12Odui3WLoPMawGylKX94sLUUBLbQttmvdWOrZXEcc5l9HdZL"
                + @"i7io44h9wdyK1RAngWPp5wSx2uS5lvBsWVWWVlW1RWlmWadroGHTPOc2cOq0rWwVVlphyaJliTqnjfBP"
                + @"++DMOVUvnIQcwBq6ioBF+NXAuqR+U3l65gijZQQgsEkIg6QIVkPBShUqahsKBAIaAS7ial9XJgsQBhaB"
                + @"E0HgDCJmcWqx2obhZVXaEuZbEtmSaxWMnC4rG5e5jeZTm5WVHR+OrShrq8RMaglDi8WC44UzeAlM4kvC"
                + @"8512x3pZ2/rdnvXY77LfjiK70OvaQIA1zNIzgUQQF2JpX2KmEtGO9sqqot+CY+DOMpGWf1VDG+FLn+DZ"
                + @"gvraFxPEkKYxpwMy5GXBga6dMPMbylMyRx0l9CEpqekc5ggsnqwRS0nusqkqYaNukUa2ek7AiHlzMYA2"
                + @"sjizbtJGmgGwXNKuJLdli2ppQ5jxeDq1h7OR7ZUTO6wLG7dKJDWy8UFuVUF7Ik/DINVaTBEVaCNCuiOY"
                + @"kML4NMmsjba10YAkTqzDLRch8Hmurw36tr62Zv1+xzIUUtDCa//TEjVhOE3xHP0Bc7UouIjlSBJrSYjo"
                + @"s0haXlOkLquCIIpJJY0VKKHwdsZxe8p10SanrwJ5lMadyPPXlKdijnCORTzEYUFrMiVLgJf0xAAYQxyZ"
                + @"Du2vJEbSxFnu4YAqxDP+6qiGuaAPdBlmMbJRsbC90dAej8d2hHQeFbntw5yj6QRtQdv0fBpDKCS2SK1V"
                + @"pfTD8wGkZhuOI/1D2kU4CYFvMU+SsCXa2RLB65m1k4UN0KjtwcB2But2BiZto1Eb7dS6tNNWc9wby/zJ"
                + @"qIEjHAl9wNiatnRKwqCywnNVVrp4ukirTpcvP/Hb5amYEwsmpFVNlYjeLMWEIQoYEusCZAfJl1RgWxx4"
                + @"1QrprBA7JxpApbQRT/lTQ7hUdh0zhxbdmxzb56Njuz0d2l005aCY2hIT1GqjVTFVLOWZluwh4ljn7JeN"
                + @"mDtDqEi2zJEwFTI1Zs4LB5LUVdXxEikq2zNMC/6jQBdhXJ8Ht7KOnYVZ56hnum27cnbbtvuZddKWzScj"
                + @"zNrcOl20rx1biXleIIFLzHwKg2JwX0iDgKNy3JE7TLo0CZAkF+5rS6cHjMcH6zmB9Lu481TMkVYkIj53"
                + @"IrSukgt0dcGFECDIB0lzAITOFhBKTKnluIEmorrULCIr8spG2O+DcmY3Dh7bJw/u28Px0BYQJOr1bY6k"
                + @"WwTzogy40ZKlKtpAVVsxx9oX0NJdNSsTp+LHPO8BB0V4q9/TWzVTISlLbEqL++ScI8xYVBUELqGuIVgv"
                + @"XTpn59cGdnl7y85g/rK6AhruXUAImVHhB7HFdOEOaqEGNP2cm2z1qer00JEYF677xd9Rnoo5AkB204Hg"
                + @"oGYn+BgRQSRR518AEPrFhAGcAIy5KJ/1eF7aYyKez/Ye2Kf3b9uTfGLx+sCSPkxBivP5Al+EHC+x6dIw"
                + @"ZwgO2ZkRMElT2lXf+idGNP5GDHLHTv8xviXcDSQOXEMHP8Q0Y5aWEWZSGkc3rUiShzijEbbI0cw5odnE"
                + @"2tXCXtjath+99Ipd7K7ZLr4rQbg8kECjWlgPWXtpixPJOwt/XUj9fMNA0YKt2LW6UzAFOL++PJ3PUQEg"
                + @"8GgaCwxyADhZwiQ3yTBBDhG0w504ZKnyYT63vdnM3r1xxx6MJzbFpywVQoOsCCVBb0HQqIVsgpH+iUHO"
                + @"HNqrS6IxqkJtid1SdlZQ0IVHZ80/FfmbNibRS0MMwexwO1Xk9zK29CUhU0ADc5YRgQqGerkUg3D8wJiJ"
                + @"2eOpxbPcXjpz3n748mt2CWYlRWV9mJNB9ZLnRQOgbPoJYlTRlkyZiiyHrE/YSjjoPlzye7+pPDVzJKGx"
                + @"IiAhDDUXEL0GwBxbO1ZuAsAJfqGLwe0gSjXEXnQTe1CX9p9vfGw/+/WHluxcwJ+seYoh39pSqO10Dmgp"
                + @"fwlAN8dCyO9T1fWaCKigX53QfbpN57/Y91BYxyusmq0LtraIeky4FOO3lAaoLkCqxjQsZR5UxSTMVwvf"
                + @"lfFchBleHE+tDXAvXr5ib738il1bI9qDj85SKK/oVUG3+CE9z2GwBFBF5n4luNqKORLsE7i/oTwlc+iU"
                + @"aKkiz1CSGGELlkBRIMnAZ60ssTbZaELS2cZcLBE8DIO9hz/5P//557aH8+1fvGDlcg0m4+yFv6RSTGIb"
                + @"CpCKgivKOkLNPfAiMBFJxfnVjeYEZuhs0I7wrDZhqzaaP9502KKXJbqNELnVlAXQFgq6qXZKhqYWBCyC"
                + @"IZF2w6BqNof4EVqT2U8uX7Z3Lly0fi/0LcuxJOSPaWOB/+p1iETF4NBc0z976rQpTQD8jeWpmbOgI7Wr"
                + @"qKQm01cSiUxgZUBotiAoiNGq1Apam4HQf/rgfft/b143212zakAIHHeI1vpEfR321U6QWtVgjKlihjOk"
                + @"2VID1mwdDPoSYwMr+MvWdwOTTsqKSf73t4t8o4jiBGu6DsQLx/RCThMS2wXSEZMEJQQsLcL+hc7hNwfD"
                + @"kX1/c8fefvU12+2F6LELoyoSZO5COmc20IiD22xoxnWPXoFKkZwUVObQ/dI3lKdijoCd5TM0BHvdaYNY"
                + @"HPwKxMpybC+S6AShpU/2h/b//OpdeyxTt7tph/OJRZ0uuUZs2RwGFRmMEXNUsffKztz2ixmKoBrGyOnq"
                + @"mLoMHAkFjFriblO+zBT9/yaWhCIBk0B4f6Ib51wzZXLUjahBoy0STZklpQtzBQoIZdIF/g6MwGLE+we2"
                + @"uHPPtsDtv3rnHXvl2ra7qnUlSDCkHA5tEw2LnDkIIW0qxFaPq+DAo9pnZY4iIWX3RPcOdEqoGxFZlce5"
                + @"taFy1u5bTie/uHHT/ubmpzbe6pqR3IECat62Yn9GcNN2YATkinw+otBU/QuU+aK65oBcYBhnVOl76Vor"
                + @"NENLJ2bsd5XmFjcjcEHMUTd+Wltd8C2bcMlS8i0yTssJDjR8E2Ex1JfMVRuT15UWkRJU5GavP/+8/dkP"
                + @"v2vrNJMo6qQPsZa7YYRq6EPtalhKtPBzK8C+pjw1czQyEBHGcoCEQHZyuAwzJqEajef293dv2buP7tp8"
                + @"d8P2DRFK2tbubmDjCBJKmIW6F2lBOwAchInaaEhTQnjOjtOJ86vrDXN0oVb2D8FWxZFr8Av3hNLc/uXS"
                + @"HHvbX7r5yyTSCEalAIdkuSV/o5EFBCJJlOksrYBZGj3ooUWK7uazY2vPc3v13AX7s7fetEuYN8I1ktW5"
                + @"MybmXo2eSGMEhIIoGZvVUM83lafzORIlJEXjU0Kkhjk1gC84vjUa2j9+dt0+ffLEpmhVQT7TQpOKAgCI"
                + @"CtKkB4GFJEFFhoNtUWnSabOikXNEBcniWIeyMLpR+7rFC/vBavuul9NkXe2d3L8qzYUvzsPcU/ZkBcsJ"
                + @"w7h/pY0YXh+7i5QX4XMUtVZoUQvp10Ct2NWDFilmPyNduLjWtz94/VV78dyW1fO5JW6SpUFiqywHR4p0"
                + @"aT/G9yQnuP92ceacwNZULw2cOqEYXa5hOUMjlLlnMKkX2+cw5uf3btj7j+/bpKot6a1bqyLHKDE91Mhw"
                + @"omnXcpAuy6l10Jy4hcqp0F4wJZBXhGr2l6pc1ujCEiQ8J1jR0qVQY3mK1k4x6Ys/oaxgp/juqUt+oBxK"
                + @"cx2rQpuhVwqw+oAqAYEsRYwpEy9lPULCS+WeFgyRT4oR1LQCpnxq9QgNQpNeIjJ9+9oL9iI5UUYqIdOm"
                + @"hF0+R6P3AkdyEINc/DucTuvRw8fQEQeG2VLk1QGSRBQpJDORVUQqSzLlNC8Bln2AnWctu1OW9neffGQ3"
                + @"Dg8sb6dEN8pRNMoM0oTUyieiiPsxCxpVqIivE5K9qKVsXARis2IMz2o0QWKlKQP5FFUNj6g5he2KdkTA"
                + @"GB+k6sEDRFUSKelx8nK/2hQnV4z3IkqoqlNtvqI5zcmmSMJhhIak6FdzTahROKv+dIuaFm/RpBZC2cJk"
                + @"xzm4zRFeoou0H9vlwYb96SvfsecxcSny2EaeJbejYgTjMYu01I7aRLiafghtqpyGxFFWfjcHwYpaE4ks"
                + @"ycaVq5By4tIhDBSqoI6GUebdyO5gg//601/bZ+ORTeLUcjqwZABx6UiDlDwlhGqkaFnPoQvqDVMiJ2Sg"
                + @"izt1MUEnHFueEQc0bCPhcIaJyByL2GrTJ/wULaVcw8wAuDOBEngC8Zo2ETVOcK9GAqCkYA/MUoUEIbNt"
                + @"KnCdVNjMLTF+wS2b7EoTlMiBryL/COa1MG/YvNAfFsVS0gb87Cgd2M1xaT/78LY9mSBQAtubFxYxfhpz"
                + @"CDgJsLrccFkgrYp2VSM5YY3Mdqhtl9wKYhdWtukUDVGjcMaidhtHFtkUYD/45Lrduf8QmwtiIF1zXfWk"
                + @"Ve+o2TnpnT9uTiCY4mie8zEzdQG2dYIfU4JJXWrqNC7gnZLAAiBLtIWtTAQmLTCB58Q3NRs6WB34kUd6"
                + @"DQyS+1Ca+56xePsiNuhL3pQTS7vLDj2x1VCdAoqPH9yw//TxZzYG5THnihJtiTPrJx1rtzLER4JJWYHX"
                + @"lBWUEiduwqkhhR3yF2XDS/KZoktUQVq+oJMWTKAt/EzLPrh+z67fvgOBJI3SKiSDDgHJO1k17Fv+rEjk"
                + @"ByvNaLRhdc2JTV8aM3PGaAgcDBU8RATwMUyJERpt0XOaCqGwKwNm56R94HFZEGOoMn106Fd13ftaAfgs"
                + @"RX3wz0d7lFAGGbUFOY62CSgooCiwMh/v3ba/ev+mjYAnh5aKWntJF5oikFgogbOqod0vilNUzh5FcWeb"
                + @"alKLEFGzezNMkexsgk8p0aJPH8/sHz75FO0BCEVuqHJCRzGmTcDq3wp7EcLLqlf9FeRyImLSyX0eqONu"
                + @"NCxDf9IcMUf7MKwFI9BND0llTqQ5EtkwYBmakV8TKjIbzhxJtfcpBrF1RumCeuRK6PqZioaTYvlWmpW8"
                + @"edsOC+27BY7xPT1bDjL7u+vv2UeHezaVpVE8pOewHiEQ4lhltW2KmhNWPpi5JOpYEr/XdWUV2M0gmGLx"
                + @"DEZlaMy9UW1/8957NiVCKcg1ZnC9pvE4IyIDmgUquyLOSUcC9lR1qN2kraYBdI80QJoA4LIHzhQxSMdi"
                + @"jqRLjMH8yvazL+1x5miEwRkkVqjvUNXwiQb5lVMAfWn7LQvNOXMq+tMhpsyDETkpwcK+4PIZ4y6Ce27d"
                + @"/vrXv7InozHPhLHHuIU/x/ro+dPVYdeWEq0ka0nouChzy8kqFb/XmJBED2PejnF6//n9D2yPuL1M2wQO"
                + @"iWlaY0kHGsUvpa5uPWj2pHHa1IGKU6o5o4s6fbr6s+Fu1wINnmpwlW1NxFerH61h0FgVsLaW9KeHJFqq"
                + @"IsqKMdIab4g/CFlgjKqKjvTA76HQlaMiZlD936pvaQ/nNFAsXFr9jk8uvnfrlh1q9rXbJkFVnrSC6+tL"
                + @"pPl/H7uCysghEisE8CM8KJc15flf3bpnH967Y/VgDY1CKtKOddc3eZhIbY454l7Nq5/QQDuCXPXUfnDk"
                + @"ziI/vyKiE9C5RhsNU9ynrRiD+ayjDrfg27g1gjkyd8HviBDOIXBQ9KN2QvuhqO2wOQHE6++hNE1Jc7Qj"
                + @"bRJ86koheLfTtxkCPS0L653Zsfdu37D7k7EN0RwciDPuBLSvFLUYaSWNH4gp5DSaAEshSk/hMeXueGL/"
                + @"cOO6Wb9vx7M5iRRBQ69v7QEJJwRUyzGdaBrBia1yGvdmPzBkZb6kKlQxRqbQiYrJ82CBNpV3u7aEuiQf"
                + @"EIMQGWw1Jo5QtKWQX+1J6wMqtEFddShgGlEW878A6TRw37LQhNxFJZrBBMdbmqouXYMlQJh8/HJKZCYf"
                + @"MxnPrXv+jP2HTz6wm8dDX0EiWkuWhAGYeLsyAtrV4hT5WudyC6evcatJUZDnLG0z7tuYBn9BPvOwmFjd"
                + @"6zhTWnRYoK6T4dhnJxUMiDE4IIdb5WTvK3QICaNUXb5EBoZIR0jAkJhAQXmVAoYILVFdsL9QjqIcAq2p"
                + @"MAVLJcMIiUxbVRU+lAIeJHZqLyFA0b10Rvs+ja7alMCmRsuesSgV02CwRES5jugYqCqrQ/uCiQAgRtAT"
                + @"0ocMATsiHbgfFfb+/Xu2T/7jskg7vrSLZxMNKsMw5Zp5rkRVhbY0o5fLxKENMcSYHM08Lv8QOxlvbeDH"
                + @"RSTlJXLkqjwkKXGYxI5T1QkTdMXL6j5nDpoDKGKO+w/XHFVAAdol2wJTqXmRTrtrHQKOWsujZjNL4UKP"
                + @"pzeAoY1AaOGgrxdwDdbzEJ9OXRoV2inQcOboZHMBSE7r0bctakogr3D0VjlQ9WNtQbWaEVdrkBhhj7E+"
                + @"Exh6Z3RsNw9HNuY6IPvIS4LVmqMYOVXq0+lorIaiQbgCxiw4TOOOzfD2svfvfkjYzPXSGQPhXOcCYuGv"
                + @"EBaqDVRNbWgQioBUFfCCVsM3yt5c1GBKoCRVITYBAFInH+bTBGhFrMHFKrdMS5OKmW1yfgdm9KkJMMmk"
                + @"agntUowRstJgNelwfKE9AZzTgH374iCrinpNc+pGRkFbaYSwq3Ot6kGfwa2lEYsEQYMRe9Op/TP+5yEu"
                + @"w4eogFOaU4Crqop8OJYFkkmqkMSUSEymoWJ/f17YL69ft7WzF2xGNLZCb8WH1dYZ46CsiMFuuNCUFQO0"
                + @"L0KJMX7gJbBWjhHGcFlrlzPNtBItlqNDW44ObKPO7SwJ6XY5tV2EaBtmZBo28VEJdYQms3Xl4I/zWsGC"
                + @"skSHZdVfuDdsn72smvUNf9woUJzgbMtZYR18TgJTCsxxVWC60h4Rb2I3jw7szsGTk+XEWvSStrOwOIXn"
                + @"feDVF5bTcCqEZdvpoEJrfn7zupXra3TUhmAao5LpgZTSFAj0pergURtCnPDiVPnCfDVIiZh6EkGQuayp"
                + @"GoZPUiraFVdTS2aH1ps+sZ35gT2/OLKr6PF58rANfI9N55YjeRrBCCLcMEhN659Hck31sytifg1w/z9L"
                + @"g+YXuOhcc17WpSZQqBXBaexMuHGuRJBaRcuyZdeids8mBAQ39h7YwfAIIRL+UiyiURin1spFBXMUDMg8"
                + @"EC3FqGDK9nAysw95sHvhPDRYYD66dCwNWDEGr+P7gkagsd9ALO35avFL2goZGdlwxH8I6sBrS/sgFcOc"
                + @"JYyJq4ltxIWdjWZ2Zr5vF2dP7GUxhzysi9nND45t9GTf5pOpmzJNhrVgtK+ZXmkONQwrCArBxY4kJ5x4"
                + @"puJmDEF2nJpzoV92dAJ8fGQFDcgJoGR62622JUpCtQxsfWD30JyHTx6DM4rRweQBYwVT9LyYGmnBtaRO"
                + @"w94aJSgnlV2/c8cmncimGqNESpMlEZlLiRiirSAJzAkKrGb9pBprbmiKn6Y3aY3+cewMcikXY6Q5tCLE"
                + @"wFQj2S08aDcubae9sAtJZReWY7uQH9r5fGibJMopJndycGjDx/s2G2G3m5lKjWetuhOC6iwIyyl4KLr0"
                + @"rEU4aFRcS3ETzJX6LDE8wkOWW8K8aBPcaCEL+wlCnyxgCj5VVGuhJVqb8ODRQzsaH8NLRabCn6vQQ4GO"
                + @"a46Q07Sq1iQfHo3t7v6B2XrfhiRQEabO1yrTgRP2dD2NtOitP6ttU8KeznDvCXN1U/AzbtYUaPC/XhS2"
                + @"mA+tS+y4DVN2bW7nqc+npV1czqwz3rd+PrcE+z0nlJ8cH1uBli+VBCsHkt9Sd+AEp7xndRuAUvUzzrCV"
                + @"f/xSdWi/rv52ccGUwFLd13BbDXOkOXoPSL4PbKzVIRJDg3Sf5sj0QoAESSF43O3Z3vHI7jx4ZCWMkVn2"
                + @"NxiAXb1GeoVDwYBBkhEtf4wkPpwUOKZNq6aSyDi81MQd+uN+Q2NKCvTJQzSmfTLEArelCWKAzJ5GkqMl"
                + @"cWQ0JxjD/LSmdEWeIntMO9JK5TFaMBgTQm5OZ/YahH9zOLIfHR3ZG6OhXZwcWzYeWk7EVskEklelmFll"
                + @"2Oo7giLZnHMV7Wh0HGGqaXtJ4hfNgHNOVwgehsX7UyS4bJHLpRNgmoFCQZurMTrMq+akFlBZaqAF85gh"
                + @"T5Ld32qysKCCU6wpDtqGdBoudNZKSEJUI5vgA8pamBjJxHpzCxJXzeZCEiLmRdK323XHbg0rG+vtM81T"
                + @"5dCtYYkzR/ZQqqQxtM/zwmZEF8ZDLd3MP6VILhoyf2KOA6vGxByYYhpeYauAQhKMBERoY2AOUECEZYoW"
                + @"tiFRSn8wJ9IMFP3Wagtn2SFhu0Q+8zZM+imRy/f3H9tzB4/tTBrZ5lrP4k5mZZdsO24TPss+I32SWOxy"
                + @"Z050V4iwwIqALYUPVEtzailJhMgaOZcVUE6kwdUswLSEOZqqCOEvWqwJOpjT8iqJF3OA1wkuk1vQXo6G"
                + @"6BlMlsyWuAAlYo1ewBxRTPeLGkoHlKoqv16Ae0VfEly9z1MsOzbsbNsegnBIUupWZSbtctIgBNJnJIae"
                + @"bTKvbYi0piRAJRlqjIqJJz5uxo58Q5XhtDoL7ClpK4gJUGlHhP2MNazi2bKmphPyI7J68iartPpmYFW9"
                + @"gzfZthyCl90ZwD+0rdl1e3Fy034627M3WxNbW07wdbXtbaxbfvkFS7/7Q0vf+qnFL3/PDnp9G7XGaNtD"
                + @"y1uPLEoeAMeeFf0DKzvUZJ9sb4i5mFnUm1s9QCv6EL8HnFmBHS/I1ivMIjnShCBnjgBWkNCFTShiIcSs"
                + @"lOecaVSNkCPAiyQCF63t1hKvjmvt76MkWUbQNce8KWqDrdIBmTUFBM4t2Wi2R8MhzBm7Myo0lUoUIX/k"
                + @"0iaV5yGtK646AIsfWCZz2gHpGqRJnmLC2pjAQmMbGkWuxBwhUmOGYE5Rblm+3IKIsVXtMeH7I7uyuGVv"
                + @"V/fszyb37NV8Hw069vdLW6++bO0f/tiya69bduVVi1563Y7XBjash8jlY2t1j6y9NrJkfWjL9SNbwJw6"
                + @"PbSoO0ZKOZcRZnemwDpHEWa2iNGS5ZQICJ81Iyod92BSYE5LSy8l/GKOGBKjGSlVs2ZoiKI+z11ktmU2"
                + @"ibrk5Z61yPfESWrj+cz2yHty5TREzhBcV2UOFcaiNdi6vaNDD/08HEU9kzSzhbJ0CYmMJFXmyl+kwqQF"
                + @"IDEbaJ8mwWJMmBBbQJBazFMfMhNVD6J0YCLaWBxYG3O1u3doL4/n9iqSvE2ENizHdgyQaXfLLl553a6+"
                + @"+Lat7zxPA0i2t19bl4RuGW8RAV0kYbuC5lzi2q7V5QaBRN/qGUIwJck7IoQdIhwjTO0U4PFJLUxHAiPi"
                + @"WitWO2gB9+IIIq0SIoXwsBi8A4NksjT5py2OWtKMdsm5yOxpvF7BzLMWLVKUlsyJQPcnIzucyfyJOQps"
                + @"YL+HtZTD2dyeoFoR2lJpCEFqRVWmit3CTuscxOU4hTl6RUMq7m9ZE3mJeFq+7k4Ws1J3xBxFLTCn7Dlx"
                + @"ooLEcvLQLhDf/+RwZj8mdH9lVtpAwxY98oCzZ+3ii2/Y1pU38E19TCvhPE5cGr137y5hPvlP+xyadYV+"
                + @"L8OUC7aYwZx8h/Z3AW8LU7VO/LFBXbc4H1hSrlF72PguzKFi52tMbZl2aQP/hdOP8VuOnvsL8FV8nGLO"
                + @"9JKVAiaK/Gwkz6+QzL3J74E5YgICoYh5WM7s/uETTsIPaSmwRFqFSJBhh/PwDqYG4TSco3s0OqrXxjkh"
                + @"gXLH6KZNDAdmRwjiccT5kEzKaCriaOWEkfihls24cYatP7Lz0z17bfLYvtsq7Qp+pwfC0yK2Ituwjavf"
                + @"tXNv/QFm7CUYg2NW+6h58XjPHn/8sU0+u2ntwyMb5GPrTPZta3QIo8e2jsSdB25YZRdJYs8hjbv4zO12"
                + @"19bbHWsrNEXIClRjjC85ynKbZ2hEs07bXwGB5vh+x01qouixhTb5Vv6Ic76W2rULdFV/H4X+oBSBEqat"
                + @"Lu3R4YG/be7iQB+R3jqbIyh6wWlGdCWnFMMgPah38TOSpYUyXIWUYFHD7YXe6lLEkSsiE6RyZPrGQIhw"
                + @"silREsFFTN7SIny29Miy1mP7YTyy/56w+i0c/lpL0+Fo6dYl6176jvUvvWHx5lk3hSVmjuTFFsM9O/j4"
                + @"fRt++KGtHwztKvZ5Z/7Ezpb37Aftuf20F9mPkZDv5Uf2cnFsV6Opnce3bNYz62FiO2iBMooFjCkxs3kf"
                + @"xvTxQR3ML/5EaxUqGCU/usjkUyRc4Amu/poINUSmEFAGBGFx7XINe3YOrfx50ukSKNV2gLAV0HOhfqBz"
                + @"69Gj/eU+OcEvP79jf//5TZuvD8y4eU54u9BKkQwbrrkFohVl8J5xU5MSq+uZcVBDTTxpgbbMm9YRRzAm"
                + @"XsytDcM7VWE75Ct/ipl4DtM2wSSMNJRx5qKdefl165077ya9KAgwMCMZ9+/d+I3d+/Bjojez7ayDKUWL"
                + @"tVaZXEjloNe2e8CRVVwr2zZGWKo2Wxj/SAv3RGfum6JJo3ZiU2qRyRSjSYs2BFZeJoZI67lRpkIMaLTD"
                + @"LcKK/o2Eh+SQ837JTUlzw7cr8v9aLB+h0dPxHsLXsX/59ju22UYwiIpbx0+Gy89GM/vZp5/Zp/sHNidr"
                + @"XUCEHA4qYdNSnsHaJki0rVSoXE0I2TVZhpYtSMaQtFgTY70ekRHRj8yDvmwxOrIt1PRF0r/Li5ntzse2"
                + @"DfFLkst684ydef0NS69es8XGpscMQjOFbfmTe/bgo49sdOu2dTEtG+11/IS0F42EOGmFJqIVUwg9xT+2"
                + @"cegdJFyr9rldeZzh84EB2PGPWqhyjPkaYorHCNCUHO7+KEI41myykVm+BsN5sNY4Fn7UF14oyMGa6NV4"
                + @"BUQL7NmijdDByDZ2J4Nx0jKZ92cpSUqAg2Tki2MyqGN7AR/+P7/4Xbu02ScX9HwIUsKIKdKuWB4NdrXS"
                + @"P32tQmuFtcZAUl1LI/BBSiAj2XLMX8UzMxgwLaeWI7HVdGh2fGyD46G9SEL7PYB4BQKdreaYwaX1B2ds"
                + @"6+JzFu/iwJF+Lf1pkSctZo/t4NandveDX9p87671cJBrSGZX/g8t1vLYOYIClIi11rPlPEp0B0OT1sg6"
                + @"yyGBxcjWNf42GdrWONSL47FdGU3speHYXjsa2uuHx/Z9iP4yQcguvqqDKWlXuS+XVVqn19hnaKc+rYLL"
                + @"RUmUb0AHNMszfUzhIithDhefqUBoJDL4cQRBzEbA/FUTmTRpr27QDNwIYPXBBg1vhxEBHDKMUK6jCKZV"
                + @"Y4zkP5BCvW9fELVUyzVsds+KASEm0VmaTW17fmQ/2MeEHc/snSH2/+Fjm5PYFlq1E/dAas3mSO+iCwA4"
                + @"5Qytih8/tPL9j+z4n35l889vkabMrE8+0UaKI8+dYAZaulwiIOQhVZJjouTYcxt3cjsiyRx1KpLbBX4M"
                + @"gwPdasRarziWRqS46FuXqG2bKO7CtI/QmL2B6XwHYfnB8cJ2ESIDt4WmFmG8UnS9g6NlYgrKtNCyi3a2"
                + @"pU3IU75Opq+XRZ+1iMzeDNxBq8XufJazC20QRhyJ+VcyJki21hB4NIa0ys6KOZoK1jsoCYgnbaIc9D2H"
                + @"uzOisUJBAkGAplizIrc+oeCVw3174/CxvXi8b2fxOQlRyJyO9gkeCtR4hEQeHR7a8NFDq/YeWH77ho0+"
                + @"vW6zm7eJGya2s+zabrph6zAxlbnJCUYgUkqmnopwEh0JkAQPRhQQcgZsRaJa+9vNBQ47B4cZ9xSePMtQ"
                + @"JWhhYn1M0jbcO49plPa8OS3t6qRAywgi5rnpE0QdvcDraQHkQhhjIssUBmH0YBaSDiE1WvLMBRgVAYo/"
                + @"/kojezNSGq2j9rG8owfHy7+6e9/+PSal7vStAIESYvr8A9Ku90fKGkD7RF4AuiSxK7FcFUgryujTepfr"
                + @"Vw727U1MyHminx6GTl/52P3OK0RgOySCZvv3Htnxkwe2nE1snTY3CHX1GqOEYqzFjPiQNfKHrnJdiKCF"
                + @"HMt8gvcqLc60VgChQZrlEzQqOIcR+kqVXurSaxXwx5p1iL7MFduA8wdLhf0STAiA29ChFQQOc4X9ii3I"
                + @"pSYEJzMS0xv9tt0cpPa4HdkRDbU0i8l5fTgpohG5AJlXmXd/8VcS/20LNEiwPooMJ52hLTdmtjVc2J8m"
                + @"m/bn77yJBk19DA4NWKANSKWwoPrcCIgpEdK0sYDyl1eRJ4WRkNW60KhDoraNb7h6NLIfHUzs5YdDW987"
                + @"ILIiaNhqW/bqJYsun7P0uSu28+LLNkbyF5iiASaqfrRvi7uPrPP42NozggsS2VoRVIGDnmMmc7Y6xhH4"
                + @"gnqeXdYKQJSU9D2p7Bb0QUCQ4aSVErgZV0SpsTCF6oTZXjGDVTq3vD21mWpE4AFnInzWGoJ1cZLbtcdz"
                + @"zHBuryAU5xC4tsbhMgkk/aKdFd1KICPysjYCmhQw91mLDBSmUoC3sFB6STjXaySc1xsIbtYWEFyfyJKq"
                + @"yqwpEAgf30HRFNMDUDLcsNaTNTJx5JocY3t5YM9NbttLk7v2nXzPNsgdWtuxld02tn8bxp0Hmy3ZFZvh"
                + @"D+xyj3YL62PmZjC16CEM5Ckt7l/Dv2wecw9R44Trx1Fhh93KDvqxTTuZzZLMJlHKFrOIFo2VkwCnfECX"
                + @"NEBV395RougzuoR/KVLZJcLrwOyMUDtaZOhgZnPaqTDJGeYSxUUrsRKoa2tAAk5w8QL53utjTN0h4f+w"
                + @"tDb+qIXgLjHLS3CvyeN84FPDxs9aoL0iQmcOzBC9S62+oUgrA3M4CJ/lQvR0I4xRTC+maS6nhTPszyD4"
                + @"cBNicy/J3qDct+fGd+za/KG9tjxCk2b2sF3a0aBHmNq34REm54h2QEbWY7+FhkCIPr0VSPNhnwixI+NK"
                + @"nzj99nxpAxCuIfy017KjtZaNBjBHITOAz/BteQeDSb4y00CyMIAZWvNOLOLhrX8ho2FOBnM6VZtrBBaa"
                + @"NkD0S0w27tZ9R0cOFzO5wJ/mJKizAaxDwy5Mp3btaGzfO8rtOQKaHsRqETwsC5iDttS0oemRsMr02YrP"
                + @"CIj4TnPNmykQCcGY6KLZUf88ipJAhcc+lETIqmlrbRfcLMblhLt5C0RocI65eZJ27cZgw27gp26SAx1h"
                + @"+jQcOCAJbMdjQkAc/q33rLz9qcU3Prbinz6w9akSzAwpb5Oc4noh4hCgxikahxYVOIXEtQvNJHTfgjDr"
                + @"+A+PkpRdxZg5T/yI3ORJJVkyY+zLhfvApc+wknfhR0ohDOx4TforbQ0B2JigaSArHxIvYBOwZODT4TmF"
                + @"sProknTsOczoi63c1o4e2iCfWZdcTkncQpOGHXI1jVpDW3oM9WTn1Dld/0pVAaRAZ92LtQIDnofO0GGC"
                + @"4Cnlcubwz5M3RSD+mp0eQEo0qxfmZqgAXGmCqs09+qZARgLXWbcH3YFdRw4/mM7tESGgXENcjdkOcb5H"
                + @"hMX/bOUH/2T2q/cs+fgz6480rUCgIYKIOdYmkeygKW07RlumkVZyzpD2mW1CkE1MypqYo9AMKSqlWS5q"
                + @"RJaaVxdSHCuClAjKH4a3FzRwQ6gfcT8BgybJskVhXULn3jwkkqITiQJmGw+KdvvcPqhqpKNDZHgBOJ4n"
                + @"Z3qB7fqcNAKLEWtuSu8Qwhy9Ts7tXsOfsF0xyTdiiGir2jDGCxclY/LlqIxbATHIMNl6pXMOH4SReKTo"
                + @"0EM3t39q1Z+WJkmaxDTkFr+RYZuzDvuYllbcRbEG9jBds1/2N+wXrZ79sujYXr5myfHAIkzaZFjYkV5N"
                + @"nI+QYBwz0iBp1vunC2ELM1Ibw169Eq6lQPg2Hz3uQaUBYHR8alpes7sYo0UjklMIjZnVSiEFEYECiqDI"
                + @"S1oFERpVY2aEbyVarK8FzohNZR4LT5o7+J0urrBvueZnuG+hV/AhepWS6yQTnpsSDc5JD2b2I8ziGyNM"
                + @"8d3PMXvAKIYu1uhSdoKi7hvC+3FTdEqC7idX9VQRw9ykKyQXk6B/7KZMWq1TGhf06zh5etCLuY0199YV"
                + @"GMj/xBBzaYR7dohdnHhIK8eIkbBi47yNnrtqNzfO2bsw586QLG2fEHS+bp0EJGg7J8paEvaWtFcgzfpg"
                + @"a0kU1Go1GT4mk1iF0JLwHOZERGNLGF/XPRiq3ItUkn43qpH13cwlOHyojv0HygCvsnfNWqLhFVJd4teU"
                + @"+8yIKmeYCw31jGHOmPRgHvXQpT4SmtiE3G2mQVGiuSqZudnK2Y6o6/B+a39uP0bbeqMDq4pD4AS/xUZg"
                + @"jjRCfYuYVOfIqjTMEIO8hkMvLk+r+1WlGFStOU81+qLrfgy3UojGKTpd2fHwkIZqfJYU1SqR9BxJr8q5"
                + @"LUja9CmRJZKd2JZ14gvW2blqo7OX7Gcw99+3l3Zze9PG7Q20C7PRGtBOG2RQ3giXTJDRlRMnxo+JorQ4"
                + @"IyOy0sSfcpa5iEpwkSPNMkltzJWPfqPZmbRI80owuOXCk0GwrqUkr9mSEJv+kgVwLdq0S9SGXwkf41Pu"
                + @"hrGA0SJMWCuHIGrBBoKRAlNG7eCbUtGBm0o0DoNg82pof7jes97Hn1g2wfRq9lFSLzqdYtBJ9RPsipTN"
                + @"/pcK9zhzlHSBrzRHK4ikIPoeqTfBOV0ipIypdKjkk2N/WM/JpOhZ7qoxt9DAtSzVkDrR0FInZ4Sph3KW"
                + @"RHJo0Ph7L9nfXGjb/z4/sOuTyvKyR+yO+C7FHE1eaaSaRDXHtsOQpISoaIuiKiV2JZI/bec27CknmcH8"
                + @"Em2CWBollu9RuKhhJHcCglVt94FnAFHX0KoBjO5Tu0RpHY6J3HhWei7tDN9BkJ8SarQLwxJMiL622KWf"
                + @"XoX5hmewldA9skdaBLJu9hYh/h8cj2x5/wFk4jkEY0XklQY5wZtyojGqkoFm3+9vnpGKaJTfAxkED3kj"
                + @"6oU5uleXdWMb39JDpfwDDEiEhCJMDYSsWKtaFqh2jQGHt5ZgGjLCyYyHYxCqiazyAjudYxKgVXxx157s"
                + @"DOz/mhza3+LU9/vnyF/WcbrkHh55ERURGZZ6C1iDVfgODysh3jKeA9WMriEK/qPQQCNOWqtn9A6qENIn"
                + @"LDX7PORwLpOrYQGP8cmqqZ3lFDM4sx5a0AFp/6Sw5mUQc70H1MUsrxe5a4m+sFEhnMqhYAuCoHG0hDAc"
                + @"gWOLfFlnAzNbHthrF/vWOrpri8NH5MT6aNmpIvApjobvfFFFSt9vih/qPjEVzrlWS3MwZb2MfuVZuB6Y"
                + @"A3A9NCcRhxt19fCOrWJvrQFrzToILEBiayvZRRrKCHVjiNjKpjBwaMV034rZWPJonWvP2+IPv2d/30vt"
                + @"P94b2Wi5izSvEeSkMCW1Qw2hkLvoGwE1UGqJlr4WaEh2QpsdiKs1YlqJM2wrz0kJc9s2RHP3QeoxPuxh"
                + @"urQDfMuITKpcDgH2CYA/pvcDED4GxgkagZkCkYiwfal1yghDl7wqA05tNeSTI2j7egvNVwppOp38KMdM"
                + @"jCLbXTtvB2hMvIvvGxC9bSKwD29adXxAP02BTiqn6O/F5ftUPSnc78xB831pGhTQ8jB9r7urF6GVgyGE"
                + @"/q2cFIZ00bMVc1xzeNbb0x/MQj/btG6M9KM5FdKYl1MrcdCLesRDRFxEPP1+ZIM17H+GSchLW4Dw2Tff"
                + @"tvnz1+x/+/Xn9iG5x2Fn0yYJPqjWi77qi2gJEzVXtKS5e44VOfqnR4jetFZB/qHAjMzQ8CGG7ggJvx/3"
                + @"7DMixU/wax+3t+wD2v2ot2GfUm+sbdqd/pY96m6TGG9jmrbJy7btKNnC0Q/oS9MdMk1CFDgIQKKK4AV/"
                + @"FVazwCMswlp73ZbDyjYTUmet2kkKe2G7Y9H+XSuH+9AFcE8TXgRf1VVpCOn3fOU+N4euOWiJmANT2uDp"
                + @"X4nneuve3v7y0ayyX16/Ze/evWfzAdrR7toUc5QmSBDSVM8I6/Axam2hhQ9KyzEjcqS+CrImetMgpCIm"
                + @"j64QCRyxLzyEuDJjcZnb+Po/2ytZZH/c2bJXlWu0JrSDVqEpE8xZG+3oKPv2N7MRFo61AmiJ7Z9i80dk"
                + @"6jkwHND2v/vssf3ySU4b3INJasVEfhkCQbs5yWa/1bHdeGBn+j3b2WjbNkKznQ1sAzgvoAHrrUP8URcz"
                + @"2yM6JOfKFdA/Ab993IlMdh9/2sL/0DbmdVTftuhsz+5mW/bv3r9hHyNcW2/+1DZ3d8CPf5gmDb8oudUH"
                + @"M/T2Q4pQrRgnTREzlOw7U9CMukBTMkwlGj4m2X1lbc3+xVtv2zaBSBc443/9F3/xlwvuPtwf2r2jQ6t7"
                + @"5AByUBBG69c8SOC6UjnnuEZrYQoc8bBV+z4rKsYo+uGMf/pEM6RKMkgcqzaZdSe2zu62HWNmDh7tY7bM"
                + @"kp5yFa28ZF/rEjiXYuo0x7yEsWKQxrSKOaGxjF+7Q461QTS3br9CYR8h6dFg12LC+VafqHAdQq5tWHv3"
                + @"nNX9bZuiXUe08WA+t9tHQ7vx6NA+fXjPHhSP8FeaEiCIWazjLxEIrV9D8Fqc948PCVXMSuI+kdC/JJUA"
                + @"PyWiC9q8MybY6WxYt4u2UXwckn8aI/MXoCX8jQkS2bw0DPITfg0TiZbIsMdo5g7u5a0rL1gfYdTiqPhf"
                + @"/a//5i+1vHV8OLU7BwdWkK3PFbH0kChuXmCetHx2obkcgFeyGCMZspPqWQtCFnA6jDVRRVR38GgP/Tsc"
                + @"AKAXbTUvEvU7NllP7FfzPf+e9CaSs05Cu42U+noF7hWacvwA4AMUmgIghSHq0vLYzKY46veOkPM6tfXd"
                + @"M3bm8kXbudCzrYsdWz87sLUzA1vHia9jBTowLRogJN3MSq3s7yT2eDmyj/bv2a9vHdoBkUW9uW22s4Wx"
                + @"nNtgdIiz1/o7NAF49bqlpjY4wuxE1idE7wDDr/dn9hgz3ev1YZhGlGGsxiShx2okX1rk+DfV/Qw1bLkG"
                + @"jnouJfrrwtwzuIO3X3iO/FC0XKA5//Yv/hLDYBWScPv4yI7RAGXlmqvxV/l8boTO9HMeeE+tPtHCQn8f"
                + @"h540l64xIfduYkoj8R596T9Aaq2br1rpEAygJVP80xIi5tw3PhxD9MQu4As8YgYuDcCKGJqykPTFaF9G"
                + @"2774DxJqLdu7hxPb43hta8t2d85ab1Bbt4MpRtA7A6JCtKzX7lt3MLDO9rr10No+Jqh/bse650mQz+yA"
                + @"54bdfzy3Xz+6b/emQ+sTBV7sZNaDkUtNn0MsTd+TGfnLZR3lTPTZp348quw+Qj1YI3QnuPEBYnyiT7VI"
                + @"85SbSWBPaw7lhEFcUqpSaXkwgdUminAFXF6/dEbkph3o9q/+7b+BOco3Irs7mdi9+dgitAZxkDYTXqNg"
                + @"mteGGeiIN+4rVmjYfQvkkhnjJHCIQeL6ytYqkZLDoyHMoT7rtaCmKU4VcxF11myyieNGAO7PIQG2fg3E"
                + @"FTmmAKev0xYQRx9AzRK9ikLgos/Vo73vHk/sPlFkf20XDTlLH6hWXRCkSCIUBtM+1Rfpa0www0SxTYn8"
                + @"YkxRTN+d/q71ds5YMujahFTgNtHmZ+RhEwRug7C9pwhRaycgnsayRacwYhLZ5zDqYYv8DDeQ9ehPwYUk"
                + @"nv/+ng0C6e+rBjKErf5QVwyS5sgURrOZncPPf/f55+wSvpFMX94AGmHo0WDbRGJ2NjZ4EhI3airu65cz"
                + @"NACsDD0iFhftF6i5VinKD0lTItRBS418XJpWXfKpASoYowaodZ37+54ZjEnrNSva6zba3rbHly7bR2z/"
                + @"YTS3u4dEbiX3YOLaeqMY06IwUvZeX5GyxZTwWHMvtCnfCMHiFtEWDjyxdcRjQGSFJSgQKg3xwyyf+sA3"
                + @"LkyvkRQ2I+Ao6d8GW9Y6u23ZxbM2eOGS5S9ctg83BvYfCZ0/3h/bwUifxFhYB4b6K/QIj+QPYtju5rpt"
                + @"dQYkWsChD+KJTg2xZZKlPWLCihEnRSQR2FTdE5HDqckNLNWFnU0fKdDwmDQDzEVi2uOmDaKFVIsInTHe"
                + @"DS0F2yit0LC91hbHOdKjUQLMi9O+8SkydyKYM1CxBIQtNR2QJT7c347Ic+YgOeOZEqEgWtH73iXIzZDA"
                + @"exDqP2CS/hY7/0mrZxOF7/ikPiYjrY7A8QhNmtkYmKYZUkn7yISvHcgjheIaw8Nk+isabKXpMMbf1yEs"
                + @"rwFqWcmIS3MRJOBGESwd9CyDMNn2ZUs3XrPx7lX763ZiPyOHekywkxHMZPI7EjKboBljW0dbBliAfDwl"
                + @"v1NOJiqKXqIl+zo8zRSVU4zRNoTMRISYxY3Bug1QQP1EDSLvg9CehK7a6HFTT69/EDnI5uuC233MjBij"
                + @"dcLSkmQOgzCDYo4CNH93RYjqXu5ULLAk+tIX22tpGQyq1YZ+wWNEnfMczNHQfR8nEyGVJSHv9MIZu3Pl"
                + @"gv0C5vz8eG63pmhbRV+YiJZyqUwvOxG9ycZ3idz6RFiYOb3rpNHlpQKWNpASBWacT7T2gLb0XYWWPs2C"
                + @"ZuM8QZ6oTvg48jAPeJVHLdINi/tXLb70ug1fvmYfDVK7NTu26XziL2/lJVKFcGiyUdoEiy0fjW0+loaJ"
                + @"WKIimtD4nhPNUREfmt3VVrRVZCf/uNFfg44wR2sDed41RxNpJVGKfMIOTv8a0hgfEuq2MCFLpJF8Rovq"
                + @"1LO/rCtz0pgpVUmTZ/c40/A1c7RIG12G+BF+QZ++EhNLmRaiPh0IEJlJvcCqXCqBgAukL9rs2ezMmv1m"
                + @"I7W/XRT2V7PSPrFNG8ZX8VnXgPkCKX0Ps1hC/KGlXb328cQTxM6iY51Ki9cxczKxEHAJs/QbOP4bP8JB"
                + @"zHAcBECYN9FaMS0oh820S7KJ0HWic1Ylz9v19hX7uW3bR0RmB3qpNsYko4Ub5Gdby/vw9pAcbG5zQv5F"
                + @"KdHXQOuC1IA2I31Tm/7UDxKg+asauKAUmjG1dkEw9OSxnVHudXbNXYW+GDkj3YBFgTmVBgOjkTPnDdR1"
                + @"G81Jm+ETAn231mKOfsrEQ2invLYyYdKUsBXFV1/m0HCX1t3pUyOae5Ezj3DItX/YTYzjPiWbOc9i3hR6"
                + @"x/qZlkHbkgtbVl45Y/fObNi7RET/OEntN6NNO5yeh8DPWasYWJ1r5eceEvoI5jzG5muqG6etOewxhEAg"
                + @"CiAvtTAEZPV7BOFNCPqSyZEDV2VfU8SS/Jj7snJK9AS2c6LH7Hl7vP0d+6h3yW60B3aItpbAA7VtA9O2"
                + @"3XpgWYpWIchTEvVaQz5aCYJbiPVuTzpFs2ES3WjWV281iDlgTG+aAp/Z2enILndj215HkIBl0dEiTWmz"
                + @"LApPKqqQFMXYyrNndu3i2TOWH43gC4ZAKtrooWe1HISFIBzrfHPNC3RXkVB+uegEIImZyh9UwQEcvQ3x"
                + @"VYxMcSAZxqIcFeQ2+OvNHUsJgW8jR+/ODu19TMpDzNUkJSTnmQVRnuitZFnfjZEJD5QXcGHjOycASQhU"
                + @"OeXyFvbDCQmYBE75CoII43RLSXBUYuo1F/SI5x8o/PUcMLMtNChVLsj9CqU1qhxpFhktQs3dpFYIhZBU"
                + @"tCe59je/oV+KaebAzqxv2nmtfg3gwezM+oqW2Y98rZdgc+aktrG1aS8897wtJlJvLtC4lqJ6BCKmaAsB"
                + @"fD5EjDrFHUf0dFXRZdFKvYsZdBa+6cm+TKvOi8Aa8yTyWY4wCXLaSKDWiC3IjSrM3N52au/jd94b7tkd"
                + @"wv2S/uVH9LMuWtQBnqKHw3dSBEPTt2t2A60CGOcDNcCqyIoGOOGfsuTiiUUgUKog8ghc97jvIcw66PS5"
                + @"N7NtEtJM6wp4dkEor7FJ+dIWDJK9jKCn1mD4F6SEPF2cQAGcYtwO9L5w5qxYh4ZjpQjb67LyNzyiFPuq"
                + @"z5ToAf+OMpHV5fMXbLvdsyWOriIS8e9+6mEAXDEoaA8dnjAoVB/MVOVIBfQCoivOacNFaY0csaI6ZxCl"
                + @"nmOGCATaOO1O1AH4pc1EuO01W1zasaMzffsNSn8jlynBgWMutQhdrw1Kg/QDGP6NnhN4QgEcr35WJleM"
                + @"UWrgmqO7AUqaIwY5YzBFaKuiLhG4BMdj7jqIM3tAPnInQ5PQcS36SAiv/RX9UrkQj8tcU/1XG0FyKb8r"
                + @"Oy7U6UM01jLfHLr2s7ad2yYxxhpIQJWFizEartJrN645sL3JBQgOkIA1VO57z121ejjG+eZoDi2LwM6Q"
                + @"VZWNFFqiLDWIZ6CC6qo40uIIJdBAG79lxRwxnCsuYSkI+ctXmiUF+RoENOlVbHatdeWsFRd3bLhBEjkg"
                + @"usFJuwPGHEqD9JOFyBpNnep/VZpT0hYxR2bU3abbQgEWLgTGaMlUDiERMiJNvWU5Q2NGvYE9Jqq6lerz"
                + @"XAla06VfzFohYpa+jNYVFFehTwGQEzuD9M+XPCmnIYJUUr+Y5LiP83YBk+bMVK4EHfxlL9rwp/wrFFBK"
                + @"zFn9LIk+qv3m1RdtK1FkQhDgSZGILOzYXfFAMueECPVEa4SrgPxKEVEUKKyuyVGKQTJxYlJMNNQl3tcX"
                + @"L6aY1QKAE5LRDEZoXGaOehRr2ONzO3bm+Rfs7KUXbdDfJrDQGFVYGInsBTgpzSbAenLAeTHFYRQGq5Or"
                + @"CwIQMdWIA7TQNQnigpymIOk8Tnt2f6nRAS1jIvLC3+kDRNIc/xY1+Gj1poi0hDkayuKvmz6NUijjj9CK"
                + @"zaRjV8+es+01Jc/m42kdNJ8nIUjtH4sg6oND3iLRDUwQ4TWncJ4c4vtXr2E/584cISIEThBdbdlx7Vld"
                + @"OFVXTNAhf2FMeOlKTPKix4gGgwaBgDOJLef1zWoxR44pTbUSJ7HpOLcpxF9s9m393Hm7dOmq9bsbVuGr"
                + @"FpjmQlMX3hdFfQtmEbcBTyXAxB+/9pUSVAlSaOgfQQX3qijRYIS0g9AkfRLgjj3B3zwiqd7vtQkYxBxN"
                + @"VRD8Ko1C2wwi62v0EhpCYReYOgVvRasaJYEOr+5etMsbW8q20GKuCRw0aEF/+t5qDf7y7AAEdeC2xoQ0"
                + @"mtpD9aL50n7wyov+w3Ja+ODf1YSjNO81SJqj7tvmIJxWR6qr4teb81J5Pe5nGmbLZCJRBbZ7OD4m2cNE"
                + @"ECH10SIJ8HDvyOZHhXUhUDYgjNbIOfcoohNhaqIjzftARVCBE5Smyy/Kl058HZBNceYoN0JQcM6LHF8C"
                + @"oZOsD+gdtFcrUMl50Jq9fttyjX4UCDVapsFSLvvItARe6YE7eWmjwNO1MicXW9hLO2ftTI+wuipsNhnZ"
                + @"6AgcobWUQB8ALOg7YOIw4rYUUtOJTvZQwc1Oy/6X//a/s8P7d0MOICKSKdfs6/2Vkn2oDSCosEuiKCBq"
                + @"wwD2Thdnwumzuj0I6kkRYZNORmLZ9sFOtRVhFhQcdAmx4xJCgKfmdhY0GCO9/f6g+QE9mZQwJrgivHTa"
                + @"i/e92qFqI1E9BY6X8JgTCIysQ/jcgaJLiF9OZbqAJ+pZgrYeA9898pPe+bO2jt9Y4GCmJJYawy5gaDEn"
                + @"6gLWDmFxChMiraEbHlq1f2DfvXzZrqyvG3kq5CaZhplaAeUMpm/963TxZyEvoLDVD+ZxFQbwFDYcYbYL"
                + @"Gz176dJFIrcJ+ceQCAOiiSmIdH+A/YcQRTX3NW6r4jg3iJ4UJ4iqiBNMnu4LloQDZy4E9ZNN5ZRPeGEa"
                + @"9HtwvpCQYw9Gmhs1uRWKGgxtnNTVrhfuP8WY8H2BcNGnN+QbXIJUOadwG5j8p56Vm0CScE/KLZnNieKO"
                + @"NLUw6FpPhNbniEks5bOFi+bC/Buo7QxrcGApwt5CM87C8O89d8m2MtrSIhGslUYtVIO0OkSwQ+6GP0os"
                + @"fd6EBhVe+i+aIwkKTzfQnh+8+oqvNR7gtMaP96yLs+qizjUqqcRVIaf/bnODbCjqxXsKhfY11VBpvI2t"
                + @"04nb5YdkczWBp2/H6Ku3PkwEgm4+xTQRq7nXB1kbZjpxqf4iMfeeIHjCFdXfLv47p57PqB0xAxnF8Xlt"
                + @"HJRDLxiAxeewVAWfw6PV15HNNQJPWD3Y2bL+1hpaI/NGXsi1DNOUwbDR6Ajtblut922Gx/bnb75pF9e5"
                + @"li3xpSKL4JZQ0q6TS1vhJMGEUGKOiCcZDOuNNS6EEyPc6HDupXO79vbLL1l1eIgzQ4SKGfdyXQwBIGXT"
                + @"NOcNhsKOI93sU7TrfXl/4bLg8QFTZ1BA3okg5jSMCaZJRGmOuUc/fKGIRuedMSKy9j26Cs+G55rntbs6"
                + @"Ak/3cSdRieCAGYpKPCumgp3uDYU9ZxDm3pmkY85G+iGn8P5Qb2PDepsD7qR/2lZCL5LKmqQEB4oR8sN9"
                + @"e+ell+zljYH1oK9eoXR1lEA5M2jUK22raz2vhdueWAqBhki6Sa9iKPxbzmtbh2tvXbtm17Ct+u6F3k7T"
                + @"i7maU1kCtNYpi0EnDYe2aQYgdaIhTtg2N6yKzrmEflFdZenHQ1rF3hIU2Vi2zkANkcg+c62mrrL7MHam"
                + @"6o1SQ1nhreLgqKo97nHaEB4qkdXclP+ci5gDzqs+HQYN67hto4pZ8vwVJg5zq88Nt9EUjaToJzs1jSHz"
                + @"pmCgraDgcGxX1jbt7WtXbB1LlOdDy+sxcGiCEVo3AiYGhW2AMSpoUF36vDeEJgVy36M3CqT+i3xmMZn7"
                + @"Lsz647fetN1eB47mOElCbAWJS9xzw5yTZPN0ccKsmNTUrzDIj8QYEeukimoNwBDJR72BR8xJtKZAGt5c"
                + @"dzOl+1fMVaeUk1781KpfquCU5rDVbvgIhLgh2wExibTCSAitasDMTaAYpLFiVQVNivvxOUpFdAuqIrcb"
                + @"40vEnJJQsiIw6MDl9qSwP3r5Nbu8xv3zMbmyhEqLVnAd9CFtC4wJYPoWSCL9dqXMjMJoqOwDeXr/EsUL"
                + @"GS1brerUGpOLGx374fe+Y5uaS8HP4HSIngpXYamyinfie6ui81Sa95FpV4TALN0XchyEAIT0fqcTugHW"
                + @"QVR7TXXtQBojXzoVjsUUmTbvQDhQf4tB9OXN6cjBaa7zX4zxRFGa05g03RM+CgttBJMLhgBXbbRH5riM"
                + @"fXo/ymlIn5OhXx/YRbC1TEyjL+m4tP/61e/b5XafiIzkejkzDWysRiIExEpuAmOgSyBoEBjawIRLWmlM"
                + @"wTiNEDjCHBLSVPP5ODjaycgrXnnuvL3+8oseEMxnY54BCPadQE7A0NFJER0oYobegfG5HZp2egoY6CHa"
                + @"BCIAqDMmENv9iarOyR1wVjY/bXyOGONiK9ND365tfpf2w1b/AzjqTGfZ+m64N/ApBASSlPCDSzJr3Ks+"
                + @"6TvMV0l7RExN/LElYdSv9GqhfExOqHBblkf/VlanRRL9xnPX7MfPb9kZnpxPZ/6xiVLT5bUmNGWSha+q"
                + @"oBFcDhVb6JRq9YdsqGAWUIIcIvribw1UwSj/nQMis4wQu03C94NrLxIknLU+RE0URlcECGiQfiFKzk/h"
                + @"Z62RWaQxijsg1UWSiO60FsC/0wYiLo0CRh1LYlEd0yfCCEGWXbYaNkdflzwv8yH7jr1YoNmFBg/JabTi"
                + @"azX248TVMRGUvs+jTyG781f7wkkIN/3pp8vcJHF/hcP2UQmiJ8EkBnuAUlA1miFlcf6LkVxD2v1dIg2j"
                + @"g0vdJkbrQmbUhEyG++eWzIbWnh3Zdy6t209e34Q+YNWn5fnUMvk04eHflm/Tlt6SoGpxJLAr0hMm6qv1"
                + @"sPkpSoEfig6DDK7Q0iChfmFpSWJVKiwctO12kds/3vrMPr5z18ZIcpL0YHAXxsiuRv6pfY2HJYO+h895"
                + @"OUEDCSc168pfUGcrB6xtQ2hJsM4jPi7RThBtVxohKsFYUUylATpA/HQlSGVgXNAaF0f2Q/tOFPZPVg05"
                + @"JVQpknAxmCdaJKOLJbTQegVfRowPxo+kRLN6i+5i1rX/6Sd/bIO8sp7GCMHBfTjWQWst9WqhGJXKjJ4U"
                + @"YGv2VJ7yd0KlDeQhksY4Q0pim4DRg/HUPr57zz68fctG2NyEiGTOVr96qI9H6Jc8YoBEzGyWizlInEc8"
                + @"TTnpOZAWReZvqJAHuum8tuGqiKPPGsspf/vSMMf7UZMNEM4k7QdGBIiaY+fiqmifq1qNE6dWFvrw+Mza"
                + @"qFeGVqXsX9natD/+/vdtlzBbbzn44DHt60kxV59RkSkPWhLg+LryVMyRdZe90sxeC3X3b/TrQ6iYvPuj"
                + @"0t6/dds+eHTfHmNzrd/zDzBoiVSnu+Yhakm0giXA4njWBWoCltDUUzkxS1WOiI3MkKIlwPaqXELJno9V"
                + @"oW+aPvex+G9b1ImYEzRnRXffrDRDps9h0b4u6BJ3iE/h0NK1jhV1bjUCmhI9JviT7nxmV3d37L955wd2"
                + @"luCpmGHy9ZDXoKEqq+jVgyjh+w3lqZjjPEcVtafRXy3A1gxgO9U7LWbDydL+8c4t+8WNz6zc6FuO6ZNv"
                + @"KLlYzrR8NyaA6OFDZS4F2Mp0aLQbprjUrpjDoQikSIlDX1Gqc8IDMOSTV1btWYqT5CuYqw9njPoXAyXU"
                + @"zbmTGyiCLM6ESWkJaUYymVt8NLTXtnbtz//wJ7ZDLqOVNVpAqajN8xgeZderfvZYfuzk58S+oTydWQMY"
                + @"z3fkOInm9NkS/d6NVkDqA1ii6wgf86vb9+3n9z63PZzjste1MblQEnVskPVtcjSxpIOzR6vcfKHXvmxX"
                + @"NVDF+wkYhMhI7+vo1w9rrQQSR/BPrbJPPqhxi29bhK4irlMcdi4IhJXGyMBJ+wPxvghvw3UJUj0/Ai80"
                + @"eTi39nhOHvO6/cmrL1itD0vgV7RkqwJ+/caOXqVUryvGKNCSH/cpErncbygBqqcoCRKcwRjN1ml+p9Yn"
                + @"UhrbL41vY/Z+9Ool+x//8I/sUtS2yee3bRu/M+D8/pM7lhKttADUJVH/gLSJXh1AAaofaAjSRKMikjbK"
                + @"a1Q9dAVpYekXv311YZDRdwYonxEcSDtwBEboNnVEf2iAhox8e1IXhohYfvuebRG0/A9/8if2zndfMII1"
                + @"625gukVwIld1p140mYlYsSV3Uf+c+13mbFWeWnP0gqzWf2lhe6Xf15EPyAh9cYz6cIR+lEjOTV0Cr713"
                + @"84H9Hz//O5sNYtt69Yr/eIVV8kHSnoB4SCzDvhPCazgVBjcJXbWFIF5AbuV/vnVR26rshCSTU3TqQSPn"
                + @"tB/611bCIDj8ST3kNcLBp/uP7I+uPmc/eOO7mqohzyltvU04rNQDUz0eE07rI+X+iBrQebWJ3VAnFH3A"
                + @"QhHcN5WnZE6I4aUtGUzQ75Dp58H00Tz94u5cA3yEhQkqoAV5euGVtMRujub2f3/4D/b+/m1LtrYB/BxY"
                + @"aJpBmCvPcQqEYxAIzAFwZe0a7/Itx1QfLab4L/FqSOVbFtca4PQ35mRuYErYNnAInoYpJwOx2ir3wRQp"
                + @"xE7J9/6URPyNnS1Luph2TJi0ryDH8fXPtNPTj6uX7KsdNd0whKPGh7p4+JlvKk8ZEACVBuk8AZPHABKk"
                + @"V6EuSi698ukGvWUm/14gRSV+KeqnNiSA+OX1j+2fPv2NTbJ1orkt0/uOmqjTp7E0aKgfYpCAauWJFMV9"
                + @"i+c9yoMwPTDK1zvTfx2NoNCUvmCY/JdvqfSn7VdLmAQ8VWg7qvU2mQakEBBg0LImmeiKKv+mYXwRXCs3"
                + @"LS+sOp5Ye1rZ+c66vX7xeXvtwkW7SK7XwQ8qB5Yg6sMXhYQNKAWpXmZOMMOSI1UgdKZoVac+lqGRmfAL"
                + @"9c/MHEk5zHEnKik+Vf0Y4rH1OVRyoJIOSyROP1KaaWkRyesjIpq/vXXLPj04sNl0al1C7nZv4OsW5hCg"
                + @"RZge6wuGIKLEVBLmW+yOM0iYkSOlHcLTZMp1QSLYVPjbYCEG6fsJKj6riCQ7g/Rfx7RXzdtQlIQZQgEu"
                + @"7VEl3gpkIHhLISFMGu8/sXI4tB0Cmu9ffMHevPC8vdDfsJ76cm0n2kyX/ga5vplT0o6KtEXjanqlyZkj"
                + @"7acQtDpz9KXHClLp9frMpfHry1Mxh+AZS6DkEoJztw9gwhjh4ytAIdNSwykaChEBeMZh19A+qt0B+6TT"
                + @"tlvHIzvAJNyFQdfv3rEHo7HV3Z5FgzX/7EpeCZsM4iC1+Bb1ozEsw8/5PL2mygfk1EnoY1W+YFIovnr/"
                + @"S2dOFRhd6tdNMG1acBFlaDjt0RkwozWao5rNrB4N7dzaur107py9fPGinVkb2GYX2CBopZ+JwfxBY9cA"
                + @"Tyo5hiQIqpgjrfAmnU4qQWtARVZDwQf7Gbi1ae+bylMyB4AQATlwSYJWNgYggnqqf40aVGzzQl/daBGl"
                + @"6QsaXCMB9Q+Ao0EtkNPE+hPM3qM8t1uTqX12dGR3hyM71tS4Zg/7mD6RWwKAGmmWVK+Aa4RCfepVEn8H"
                + @"SP9cMzjpW0HaoHLavDWnnIPacKPG/pRrhZU/IqpWJeiHMgryltI26fs7Z8/bC+ubdvXMjq2RcOq6DF+h"
                + @"ZxL5QzE4+EjBtWKKtu6+nCmhUymOgg9pi6q0R8xq/z6YoyKkdKNLCnVVxCghq2ta96bF43r72T9BKcCJ"
                + @"7FINgmqpkF4v0X0AJiD1U4xPxhO7f3hgj0ZH9mQ4tv0R2oSm+ScgYUKwOWiRtvg5fVIZVnvfKuo3HK3O"
                + @"NQyDQfqn4r7I/+ufvuEpwqIdsxztrqwDIbeA7TyaIm3Z7nft7Oa6PuLEvVqaJVgUFKHBmOECDdZqJU3g"
                + @"eEJJd9q6b2FfQiu4xB8xQbGMYJa26Jxfo0ropLTfVJ6KOVJPf7udO+eYgqkUAIj0YA8roI/RKapR+Ftl"
                + @"qC25jf9oNkRKCAj0jYNWq21DvKe+vijTLIQy7hHeWrkyIfR8MoY545EdYsYejia2h586KBamQZCFlj7h"
                + @"k7CPIAthKOD5lQLxxRQkUyW8OCu95x84BC0rbNAtrJuiIcvMzsV9u5yt2RWClV1MV0+TiYoVKDkknXsy"
                + @"7B4QuNlierVis8oSAoHIo1P5l1VyKeaoiAkSYmkMl/14VVzDnHpfh8MX5ek0hzu0RElNaePSoH9Aoo4E"
                + @"uMIszWdozZbmH4LU6B7uhShaxVnh4P2X4DnWB7zRByRHzxJy0rqkS1+2nYD8wWxqTyYwazaxY0zgtNT7"
                + @"oRAMIdGr+Vreqh/BqLhXW9WTFfyEse7sMaUJ0aAiQn2C2X/BFni24fNWO7Kt7sC28Xebnb715Odo32km"
                + @"CvN8RRSnpVb65UHhptlOTUZqZY1wU5VvlRkXovz1x530wt/3Q9E1pxX4rjRMAYKT9RvKUzFHNyhcFhjy"
                + @"IzJl4SxRGXqpMFIM0Ad79GlG/yYOxFDGn6N2U6rkt6d5C/b8Oy9ImRiu0XYfmXGu16ZfQk86sK2LUUQy"
                + @"KyR3WsxslE9sjgk6HuqXf7m1YchXGSSoNHouRmQwSd8J0BqwLmZL69v0KZkdbtLnTISS8lk5aA3hu2/g"
                + @"efkLCU5Y7K6Tp0gkE0kRTRWjhnylEVrOhRHnlV6IGdIqKlu9taGkWhE6BAM/hJFI75vKUzNHis3toSNB"
                + @"0ZwNDo6OBLOqEjY6DtJF6gokJUzy1/8EENGb3tOUrqdQxj9wrUPMl2ZjJeHeVZAFTxLD7CjIU5XzKLRW"
                + @"Xy6r+t8QzIGgDw06npSvYCfYMo3IKjKkGRHVp+rVl4+mcxOPy3Tpk8XoCUoEsWkHKEIjFN228sPq1+Fj"
                + @"N2z5oxt0iRuCxoS+V1qjB33YSnh+bTH7L6r4JtUrCcTJAAAAAElFTkSuQmCC";

            }
        }
    }

    /// <summary>Per-row thumbnail lifecycle in the Thumbnails view.</summary>
    public enum ThumbnailState
    {
        /// <summary>Not requested yet (or not an image / not applicable).</summary>
        None,
        /// <summary>Generation has been kicked off on a background thread.</summary>
        Pending,
        /// <summary><see cref="AFileEntry.Thumbnail"/> holds a decoded bitmap.</summary>
        Loaded,
        /// <summary>Generation was attempted and produced nothing — show a generic icon.</summary>
        Failed
    }

    public class AFileEntry
    {
        public bool Typ { get; set; }
        public string Name { get; set; }
        public string FileSize { get; set; }
        public string FileDate { get; set; }
        public string Dirs { get; set; }
        public string Files { get; set; }
        public string Flags { get; set; }

        /// <summary>The colour label and tags ("Red · work"); a column only while some row has one.</summary>
        public string Tags { get; set; } = "";

        /// <summary>The git status word (Modified, Untracked…); a column only inside a git work tree.</summary>
        public string Git { get; set; } = "";

        // The colour label, tinting the row, and the whole label for tag: filters. FIELDS, for the
        // same reason as CompareState below.
        public LabelColour LabelColour;
        public FileLabel Label = FileLabel.Empty;

        // Directory-compare color state. Deliberately a FIELD, not a property: the grid renders one
        // column per public property (reflection), so a property here would show as a stray column.
        public RowCompareState CompareState;

        // Thumbnail state for the Thumbnails view. Both are FIELDS, not properties, for the same
        // reflection reason as CompareState above — a property here would appear as a stray column in
        // List view. Thumbnail is null until generated (or when generation fails / isn't applicable).
        public Avalonia.Media.Imaging.Bitmap? Thumbnail;
        public ThumbnailState ThumbState = ThumbnailState.None;

        // Where a symbolic link points (as written in the link), or null for anything else. A
        // FIELD for the same reason as above: a property would become a column.
        public string? LinkTarget;

        // A folder's calculated size in bytes (Calculate Folder Sizes), or −1 when not measured. A
        // FIELD for the same reason as above.
        public long FolderBytes = -1;

        //public bool FileSizeCollapsedNumber { get; set; } = false;
        
        public AFileEntry(string name, long filesize, bool isdirectory)
        {
            Name = name;

            if (filesize > 0)
            {
                //FileSize = filesize.ToString();
                FileSize = ConvertNumberToReadableString(filesize);
            }
            else
            {
                FileSize = "";
            }

            //FileSize = filesize;
            Typ = isdirectory;
            
            FileDate = "";

            Dirs = "";
            Files = "";
            Flags = "";
        }

        public AFileEntry(string name, long filesize, bool isdirectory, string flags)
        {
            Name = name;

            if (filesize > 0)
            {
                //FileSize = filesize.ToString();
                FileSize = ConvertNumberToReadableString(filesize);
            }
            else
            {
                FileSize = "";
            }

            //FileSize = filesize;
            Typ = isdirectory;

            FileDate = "";

            Dirs = "";
            Files = "";
            Flags = flags;
        }

        public AFileEntry(string name, long filesize, bool isdirectory, string flags, string FileTimeString)
        {
            Name = name;

            if (filesize > 0)
            {
                //FileSize = filesize.ToString();
                FileSize = ConvertNumberToReadableString(filesize);
            }
            else
            {
                FileSize = "";
            }

            //FileSize = filesize;
            Typ = isdirectory;

            FileDate = FileTimeString;

            Dirs = "";
            Files = "";
            Flags = flags;
        }

        public AFileEntry(string name, long filesize, bool isdirectory, int directories, int files, string flags)
        {
            Name = name;
            if (filesize > 0)
            {
                //FileSize = filesize.ToString();
                
                FileSize = ConvertNumberToReadableString(filesize);
            }
            else
            {
                FileSize = "";
            }

            //FileSize = filesize;
            Typ = isdirectory;

            FileDate = "";

            if (directories > 0)
            {
                Dirs = directories.ToString();
            }
            else
            {
                Dirs = "";
            }

            //Directrories = directories;

            if (files > 0)
            {
                Files = files.ToString();
            }
            else
            {
                Files = "";
            }

            Flags = flags;

            //Files = files;
        }
        
        
        public string ConvertNumberToReadableString(long number)
        {
            string[] units = { "b", "Kb", "Mb", "Gb", "Tb" };
            double val = number;
            int unit = 0;
            while (val >= 1024 && unit < units.Length - 1)
            {
                val /= 1024;
                unit++;
            }
            return string.Format("{0:0.##}{1}", val, units[unit]);
        }
    }

    public class ThePanelSetup
    {
        // for communicating the Grid setup into dialogs when needed
        // rather than handing each sub-element into the dialog vis separate parameters

        public ThePanelSetup(TaiDataGrid primaryGrid, string primaryPath, TaiDataGrid secondaryGrid, string secondaryPath)
        {
            PrimaryGrid = primaryGrid;
            PrimaryPath = primaryPath;
            SecondaryGrid = secondaryGrid;
            SecondaryPath = secondaryPath;
        }

        public TaiDataGrid PrimaryGrid { get; set; }
        public string PrimaryPath { get; set; }
        public TaiDataGrid SecondaryGrid { get; set; }
        public string SecondaryPath { get; set; }
    }
}
