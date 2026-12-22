using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using Avalonia.Input;
using DirOpusReImagined.FileSystem;
using DirOpusReImagined.FileSystem.Archive;
using DirOpusReImagined.FileSystem.Rclone;
using DirOpusReImagined.FileSystem.Servers;
using Tomlyn;
using Bitmap = Avalonia.Media.Imaging.Bitmap;
using Color = Avalonia.Media.Color;
using Image = Avalonia.Controls.Image;

namespace DirOpusReImagined
{
    public partial class MainWindow : Window
    {
        #region Local Variables
        
        
        private Avalonia.Rect LRB = new Avalonia.Rect();
        private Avalonia.Rect RRB = new Avalonia.Rect();
        private Avalonia.Size OrigSize = new Avalonia.Size();

        private List<string> ImageStuff = new List<string>();

        private List<ButtonEntry> TheButtons = new List<ButtonEntry>();

        
        
        private string StartRightPath = "";
        private string StartLeftPath = "";

        private Stack<string> _lpHistory = new Stack<string>();
        private Stack<string> _rpHistory = new Stack<string>();

        // Forward-navigation stacks (populated by Back, consumed by Forward, cleared by new nav).
        private Stack<string> _lpForward = new Stack<string>();
        private Stack<string> _rpForward = new Stack<string>();

        /// <summary>Pushes <paramref name="path"/> onto a panel's Back history and clears its Forward
        /// stack — the standard "a new navigation invalidates forward" behavior.</summary>
        private void PushHistory(bool isLeft, string path)
        {
            if (isLeft) { _lpHistory.Push(path); _lpForward.Clear(); }
            else        { _rpHistory.Push(path); _rpForward.Clear(); }
        }

        /// <summary>
        /// The panel that currently has keyboard focus. Keyboard-driven file operations
        /// (added in later phases) act on this panel. Defaults to the left grid.
        /// </summary>
        private TaiDataGrid _activeGrid;

        /// <summary>Per-panel sort order (column + direction), driven by clicking column headers.</summary>
        private SortSpec _lpSort = SortSpec.Default;
        private SortSpec _rpSort = SortSpec.Default;

        /// <summary>Open folder tabs per side. The active tab's state lives in the panel's live
        /// fields (path/history/sort/filter); the others are snapshots restored on switch.</summary>
        private readonly List<PanelTab> _lpTabs = new();
        private readonly List<PanelTab> _rpTabs = new();
        private int _lpActiveTab;
        private int _rpActiveTab;

        /// <summary>Path of the configuration file the app loaded (or will write the theme choice to).</summary>
        private string _configFilePath;

        /// <summary>Guards the theme ComboBox handler while its initial selection is being set.</summary>
        private bool _themeUiReady;

        private bool UseIntegratedImageViewer = true;
        
        private string LastButtonPopupName = "";
        
        private AFileEntry LastFileHovered = null;

        private PopUp _pop;

        private List<object> _lpUnfilteredItems = new List<object>();
        private List<object> _rpUnfilteredItems = new List<object>();

        // True while the panels are showing a directory comparison (Cmp button toggles it).
        private bool _comparing;

        #endregion
        
        public MainWindow()
        {
            InitializeComponent();

            ProviderRegistry.Register(new RcloneFileProvider());
            ProviderRegistry.Register(new ArchiveFileProvider());
            FileUtility.PanelPopulated += OnPanelPopulated;
            InitUndo();
            InitRecentFolders();
            InitButtonBanks();
            InitFlatView();
            InitLabels();
            InitSyncBrowse();
            InitFolderRules();
            InitCommandLine();
            InitFolderTree();
            InitSyncJobs();
            InitOutsideDragDrop();
            InitArchiveWriteBack();
            InitLayouts();
            InitSavedFilters();
            PaletteButton.Click += (_, _) => OpenCommandPalette();
            InitColumns();
            // Give the left panel keyboard focus once the window is up. Without this nothing holds
            // focus at startup, so the arrow keys, type-ahead and the F-key verbs all do nothing
            // until the user clicks a panel. Focus() needs the control attached to the visual tree,
            // which Opened guarantees and the constructor does not. GotFocus (wired below) also
            // paints the active-panel frame, so the active side is visible from the first frame.
            Opened += (_, _) => LPgrid.Focus();

            InitOutsideRelease36();
            InitAccessibility();
            Closing += (_, _) => RcloneService.Shutdown();
            Closing += (_, _) => CleanupToolTemp();
            Closing += (_, _) => SaveTabsToConfig();   // persist open tabs + active (incl. navigation)
            Closing += (_, _) => SaveUseTrashToConfig();
            Closing += (_, _) => { CapturePreviewSize(); SavePreviewSizeToConfig(); };
            Closing += (_, _) => SaveViewModesToConfig();
            Closing += (_, _) => StopAllWatchers();

            // Panel-to-panel (and folder-drop) drag and drop.
            LPgrid.FilesDropped += OnPanelFilesDropped;
            RPgrid.FilesDropped += OnPanelFilesDropped;

            // Active-panel tracking: whichever grid holds keyboard focus is the active panel.
            // Keyboard-driven file verbs (later phases) target this panel.
            LPgrid.GotFocus += (_, _) => SetActivePanel(LPgrid);
            RPgrid.GotFocus += (_, _) => SetActivePanel(RPgrid);
            _activeGrid = LPgrid;

            // Keyboard navigation: Backspace goes up a level (reusing the Back button logic);
            // Tab moves the active-panel focus to the other grid.
            LPgrid.NavigateUpRequested += (_, _) => LPBackButton_Click(null, new RoutedEventArgs());
            RPgrid.NavigateUpRequested += (_, _) => RPBackButton_Click(null, new RoutedEventArgs());
            LPgrid.NavigateForwardRequested += (_, _) => LPForwardButton_Click(null, new RoutedEventArgs());
            RPgrid.NavigateForwardRequested += (_, _) => RPForwardButton_Click(null, new RoutedEventArgs());
            LPgrid.SwitchPanelRequested += (_, _) => RPgrid.Focus();
            RPgrid.SwitchPanelRequested += (_, _) => LPgrid.Focus();

            // Keyboard file verbs (F2/F5/F6/F7/F8/Del) target the panel that raised them.
            LPgrid.VerbRequested += OnPanelVerbRequested;
            RPgrid.VerbRequested += OnPanelVerbRequested;

            // Wildcard selection (Select/Deselect by pattern, Invert) on the panel that raised it.
            LPgrid.SelectionActionRequested += OnPanelSelectionActionRequested;
            RPgrid.SelectionActionRequested += OnPanelSelectionActionRequested;

            var globalMEM = SystemInfo.PhysicalMemory.GetTotalBytes();

            this.Title += " " + (globalMEM / 1024 / 1024 / 1024).ToString() + " GB ";
            
            // Apply The Settings if possible
            // Search order:
            // 1. Current working directory
            // 2. Directory where the executable lives
            // 3. Platform-specific config location:
            //    - macOS: ~/Library/Application Support/dori/Configuration.xml
            //    - Linux/Unix: ~/.config/dori/Configuration.xml
            //    - Windows: %APPDATA%\dori\Configuration.xml

            string configFile = FindConfigurationFile();
            _configFilePath = configFile;
            ServerStore.ConfigPath = configFile;
            if (configFile != null)
            {
                ApplyButtonSettingsFromXml(configFile, this);
            }

            // Restore the saved Light/Dark/System theme choice (defaults to Light) and sync the picker.
            LoadThemeFromConfig();
            LoadUseTrashFromConfig();
            LoadKeepRcloneWarmFromConfig();
            LoadVerifyCopiesFromConfig();
            LoadTransferAndSortOptions();
            LoadPreviewSizeFromConfig();
            LoadUiScaleFromConfig();
            LoadViewModesFromConfig();

            // Always clean up any rclone daemon we leaked from a previous crash/force-quit (keeps the
            // still-warm one when keep-warm is enabled). Must run after the setting is loaded.
            RcloneService.CleanupOrphans();

            MainWindowGridContainer.SizeChanged += MainWindowGridContainer_SizeChanged;

            //Bitmap B1 = LoadImage(ImageStrings.BackButton);

            string assetsDir = FindAssetsDirectory();
            if (assetsDir != null)
            {

                Bitmap B2 = new Bitmap(Path.Combine(assetsDir, "BackFolder.png"));
                Bitmap B3 = new Bitmap(Path.Combine(assetsDir, "Drives.png"));
                Bitmap B4 = new Bitmap(Path.Combine(assetsDir, "LeftArrow.png"));
                Bitmap B5 = new Bitmap(Path.Combine(assetsDir, "RightArrow.png"));
                Bitmap B6 = new Bitmap(Path.Combine(assetsDir, "LeftRightArrows.png"));

                Image I1 = new Image();
                Image I2 = new Image();
                Image I3 = new Image();
                Image I4 = new Image();
                Image I5 = new Image();
                Image I6 = new Image();
                Image I7 = new Image();

                I1.Source = B2;
                I1.Width = RpBackButton.Width + 8;
                I1.Height = RpBackButton.Height + 8;

                I2.Source = B2;
                I2.Width = LpBackButton.Width + 8;
                I2.Height = LpBackButton.Height + 8;

                I3.Source = B3;
                I3.Width = 24;
                I3.Height = 24;

                I4.Source = B3;
                I4.Width = 24;
                I4.Height = 24;

                I5.Source = B4;
                I5.Width = 12;
                I5.Height = 12;

                I6.Source = B5;
                I6.Width = 12;
                I6.Height = 12;

                I7.Source = B6;
                I7.Width = 12;
                I7.Height = 12;


                // Back/Forward use matching text arrow glyphs (set in XAML) rather than the
                // folder-back image, so the pair looks consistent. I1/I2 are left unused.

                SwapButton.Content = I7;
                LeftToRightButton.Content = I5;
                RightToLeftButton.Content = I6;

                LpDriveButton.Content = I3;
                RpDriveButton.Content = I4;
            }
            else
            {
                this.Title = "The ASSETS Folder is missing. Some Icons will not display correctly";

            }

            RPgrid.TruncateColumnLength = 30;
            LPgrid.TruncateColumnLength = 30;

            RPgrid.TruncateColumns.Add("Name"); // truncate the NAME column if its more than 30 characters
            LPgrid.TruncateColumns.Add("Name"); // truncate the NAME column if its more than 30 characters

            LPgrid.GridItemDoubleClick += LPgrid_GridItemDoubleClick;
            RPgrid.GridItemDoubleClick += RPgrid_GridItemDoubleClick;

            LPgrid.GridItemClick += LPgrid_GridItemClick;
            RPgrid.GridItemClick += RPgrid_GridItemClick;
            
            LPgrid.GridHover += Handle_GridHover;
            RPgrid.GridHover += Handle_GridHover;


            LPgrid.GridContextCalculateAllSizes += Handle_CalculateAllFolderSizes;
            RPgrid.GridContextCalculateAllSizes += Handle_CalculateAllFolderSizes;

            LPgrid.GridContextPermissions += Handle_Permissions;
            RPgrid.GridContextPermissions += Handle_Permissions;

            LPgrid.GridContextCopyPath += Handle_CopyPath;
            RPgrid.GridContextCopyPath += Handle_CopyPath;

            LPgrid.GridContextView += Handle_ViewFile;
            RPgrid.GridContextView += Handle_ViewFile;

            // Click a column header to sort that panel by it; right-click for the sort menu.
            LPgrid.GridHeaderClicked += OnGridHeaderClicked;
            RPgrid.GridHeaderClicked += OnGridHeaderClicked;
            LPgrid.GridHeaderRightClicked += OnGridHeaderRightClicked;
            RPgrid.GridHeaderRightClicked += OnGridHeaderRightClicked;

            // Folder-tab keyboard shortcuts (Ctrl+T/W, Ctrl+Tab, Ctrl+PageUp/Down).
            LPgrid.TabActionRequested += OnPanelTabAction;
            RPgrid.TabActionRequested += OnPanelTabAction;

            LPgrid.GridContextCopyFullPath += Handle_CopyFullPath;
            RPgrid.GridContextCopyFullPath += Handle_CopyFullPath;

            LPgrid.GridContextTerminalHere += Handle_TerminalHere;
            RPgrid.GridContextTerminalHere += Handle_TerminalHere;

            foreach (var right in new[] { "FileSize", "FileDate", "Dirs" })
            {
                LPgrid.JustifyColumns.Add(right);
                RPgrid.JustifyColumns.Add(right);
            }
            
            LPpath.KeyUp += LPpath_KeyUp;
            RPpath.KeyUp += RPpath_KeyUp;

            LPfilter.KeyUp += LPfilter_KeyUp;
            RPfilter.KeyUp += RPfilter_KeyUp;
            LPfilterClear.Click += LPfilterClear_Click;
            RPfilterClear.Click += RPfilterClear_Click;

            LPgrid.GridItemClick += (_, _) => UpdateStatusBar();
            RPgrid.GridItemClick += (_, _) => UpdateStatusBar();

            // The preview window tracks whichever panel the user is driving, not the one that
            // opened it, so switching panels retargets it without a second keystroke.
            LPgrid.GridItemClick += (_, _) => { _previewFromLeft = true;  SchedulePreviewRefresh(); };
            RPgrid.GridItemClick += (_, _) => { _previewFromLeft = false; SchedulePreviewRefresh(); };

            //ChkShowHidden.PointerReleased += ChkShowHidden_Checked;

            if (LPpath.Text != null)
                if (ChkShowHidden != null)
                    FileUtility.PopulateFilePanel(LPgrid, LPpath.Text,
                        ChkShowHidden.IsChecked != null && ChkShowHidden.IsChecked.Value);
            CaptureUnfilteredItems(LPgrid, ref _lpUnfilteredItems);
            if (RPpath.Text != null)
                if (ChkShowHidden != null)
                    FileUtility.PopulateFilePanel(RPgrid, RPpath.Text,
                        ChkShowHidden.IsChecked != null && ChkShowHidden.IsChecked.Value);
            CaptureUnfilteredItems(RPgrid, ref _rpUnfilteredItems);
            UpdateStatusBar();

            // Restore each panel's saved List/Thumbnails view (generates thumbnails if applicable).
            ApplyViewMode(LPgrid, isLeft: true,  AppOptions.LeftViewMode);
            ApplyViewMode(RPgrid, isLeft: false, AppOptions.RightViewMode);

            // Seed one tab per side from the initial start paths.
            _lpTabs.Add(new PanelTab(LPpath.Text ?? "") { Sort = _lpSort });
            _rpTabs.Add(new PanelTab(RPpath.Text ?? "") { Sort = _rpSort });
            _lpActiveTab = 0;
            _rpActiveTab = 0;
            // Restore any tabs saved from a previous session (replaces the seeded single tab).
            LoadTabsFromConfig();
            LoadRecentFoldersFromConfig();
            LoadColumnsFromConfig();
            RenderTabBar(isLeft: true);
            RenderTabBar(isLeft: false);

            // A restored cloud tab lists before the rclone daemon has cold-started, so its first
            // populate can sit at "Loading…" until the daemon (and any OAuth token refresh) is ready.
            // Warm the client in the background and re-populate once it's confirmed up, so the panel
            // self-heals instead of needing the user to navigate away and back.
            WarmRestoredCloudTabs();

            // Breadcrumb bar setup — switch from TextBox to breadcrumb mode
            // after initial load so TextBox.Text is reliably set during config loading
            ExitPathEditMode("LP");
            ExitPathEditMode("RP");
            LPbreadcrumbBorder.PointerPressed += (_, _) => EnterPathEditMode("LP");
            RPbreadcrumbBorder.PointerPressed += (_, _) => EnterPathEditMode("RP");
            LPpath.LostFocus += (_, _) => { if (LPpath.IsVisible) ExitPathEditMode("LP"); };
            RPpath.LostFocus += (_, _) => { if (RPpath.IsVisible) ExitPathEditMode("RP"); };

            WireUpButtonHandlers();

            var version = Assembly.GetExecutingAssembly().GetName().Version;
            if (version != null)
                Title = Title + " " + version.ToString();
        }

        private void Handle_GridHover(object? sender, GridHoverItem e)
        {
            if (e.ItemUnderMouse is null)
            {
                ToolTip.SetIsOpen((TaiDataGrid)sender,false);
                
                return;
            }
            
            if (e.ItemUnderMouse is AFileEntry)
            {
                AFileEntry af = (AFileEntry)e.ItemUnderMouse;
                
                if (LastFileHovered != null && LastFileHovered.Name == af.Name)
                {
                    return;
                }
                
                ToolTip.SetIsOpen((TaiDataGrid)sender,false);
                //
                
                SetToolTipForGridItem((TaiDataGrid)sender, af);
            }
    
        }

        private async void Handle_Permissions(object? sender, GridHoverItem e)
        {
            if (e.ItemUnderMouse is not AFileEntry entry) return;

            var grid = sender as TaiDataGrid;
            var currentPath = grid == LPgrid ? LPpath.Text : RPpath.Text;
            var separator = Path.DirectorySeparatorChar;
            var filePath = currentPath.TrimEnd(separator) + separator + entry.Name;

            var dialog = new PermissionsDialog(filePath);
            await dialog.ShowDialog(this);
        }

        private async void Handle_CopyPath(object? sender, GridHoverItem e)
        {
            if (e.ItemUnderMouse is not AFileEntry entry) return;

            var grid = sender as TaiDataGrid;
            var currentPath = grid == LPgrid ? LPpath.Text : RPpath.Text;

            if (this.Clipboard != null)
                await this.Clipboard.SetTextAsync(currentPath);
        }

        private async void Handle_CopyFullPath(object? sender, GridHoverItem e)
        {
            if (e.ItemUnderMouse is not AFileEntry entry) return;

            var grid = sender as TaiDataGrid;
            var currentPath = grid == LPgrid ? LPpath.Text : RPpath.Text;
            var separator = Path.DirectorySeparatorChar;
            var fullPath = currentPath.TrimEnd(separator) + separator + entry.Name;

            if (this.Clipboard != null)
                await this.Clipboard.SetTextAsync(fullPath);
        }

        /// <summary>
        /// If no bookmarks exist yet, synthesizes a default BOOKMARKS.MD from the common
        /// folder locations that were previously offered as hardcoded drive-preset buttons
        /// (Home, Root, Desktop, Documents, Pictures). Paths are resolved for the current
        /// user/OS so the seeded file is portable rather than machine-specific.
        /// </summary>
        private void SeedDefaultBookmarksIfEmpty()
        {
            try
            {
                if (Bookmarks.BookmarkStore.Load().Count > 0) return;

                var defaults = new List<Bookmarks.Bookmark>();

                void Add(string name, string path)
                {
                    if (!string.IsNullOrWhiteSpace(path))
                        defaults.Add(new Bookmarks.Bookmark(name, path));
                }

                // On Windows GetRootDirectoryPath() maps to the "My Computer" shell folder,
                // which has no filesystem path; fall back to the system drive root (e.g. C:\).
                string root = GetRootDirectoryPath();
                if (string.IsNullOrWhiteSpace(root))
                    root = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)) ?? "";

                Add("Home", GetHomeDirectoryPath());
                Add("Root", root);
                Add("Desktop", GetDesktopDirectoryPath());
                Add("Documents", GetDocumentsDirectoryPath());
                Add("Pictures", GetPicturesDirectoryPath());

                if (defaults.Count > 0)
                    Bookmarks.BookmarkStore.Save(defaults);
            }
            catch
            {
                // Seeding is best-effort; a read-only app folder just means no seed file.
            }
        }

        /// <summary>
        /// Handles the click event of the "Rename Left Button".
        /// @param sender The source of the event.
        /// @param e The event data.
        /// </summary>
        private void RenameLeftButton_Click(object? sender, RoutedEventArgs e)
        {
            Button B = (Button)sender;
            ToolTip.SetIsOpen(B,false);
            
            bool fileselected = false;

            if (LPgrid.SelectedItems.Count > 0)
            {
                foreach (AFileEntry af in LPgrid.SelectedItems)
                {
                    if (true) //(!af.Typ)
                    {
                        fileselected = true;
                        break;
                    }
                }
            }

            if (!fileselected)
            {
                MessageBox MB = new MessageBox("You have to have a file or a folder selected in the Left panel", "Selection Required");
                MB.ShowDialog(this);
                return;
            }

            RenameFileInterface fi =
                new RenameFileInterface(LPgrid, LPpath.Text+"",
                    RPgrid,RPpath.Text+"", ChkShowHidden.IsChecked.Value);
            fi.Renamed = PushUndo;
            fi.Show(this);
            
        }

        /// <summary>
        /// Handles the Click event of the RenameRightButton.
        /// </summary>
        /// <param name="sender">The object that raises the event.</param>
        /// <param name="e">The
        private void RenameRightButton_Click(object? sender, RoutedEventArgs e)
        {
            Button B = (Button)sender;
            ToolTip.SetIsOpen(B,false);
            
            bool fileselected = false;

            if (RPgrid.SelectedItems.Count > 0)
            {
                foreach (AFileEntry af in RPgrid.SelectedItems)
                {
                    if (true)//(!af.Typ)
                    {
                        fileselected = true;
                        break;
                    }
                }
            }

            if (!fileselected)
            {
                MessageBox MB = new MessageBox("You have to have a file selected in the Right panel", "Selection Required");
                MB.ShowDialog(this);
                return;
            }

            
            RenameFileInterface fi =
                new RenameFileInterface(RPgrid, RPpath.Text+ "",
                    LPgrid,LPpath.Text + "", ChkShowHidden.IsChecked.Value);
            fi.Renamed = PushUndo;
            fi.Show(this);
            
        }

        /// <summary>
        /// This method wire up the event handlers for the buttons in the UI.
        /// </summary>
        private void WireUpButtonHandlers()
        {
            #region Click  Handlers
            
            SwapButton.Click += SwapButton_Click;
            LeftToRightButton.Click += LeftToRightButton_Click;
            RightToLeftButton.Click += RightToLeftButton_Click;

            AllRightButton.Click += AllRightButton_Click;
            AllLeftButton.Click += AllLeftButton_Click;
            
            ClearLeftButton.Click += ClearLeftButton_Click;
            ClearRightButton.Click += ClearRightButton_Click;

            CopyLeftButton.Click += CopyLeftButton_Click;
            CopyRightButton.Click += CopyRightButton_Click;

            MoveLeftButton.Click += MoveLeftButton_Click;  
            MoveRightButton.Click += MoveRightButton_Click;

            RpBackButton.Click += RPBackButton_Click;
            LpBackButton.Click += LPBackButton_Click;
            LpForwardButton.Click += LPForwardButton_Click;
            RpForwardButton.Click += RPForwardButton_Click;

            LpCloudButton.Click += async (_, _) => await ShowCloudRemotesAsync(LpCloudButton, "LP");
            RpCloudButton.Click += async (_, _) => await ShowCloudRemotesAsync(RpCloudButton, "RP");

            LpDriveButton.Click += (_, _) => ShowDrives(LpDriveButton, "LP");
            RpDriveButton.Click += (_, _) => ShowDrives(RpDriveButton, "RP");

            CompareButton.Click += CompareButton_Click;
            CmpQuickItem.Click += async (_, _) => await RunCompareAsync(content: false);
            CmpContentItem.Click += async (_, _) => await RunCompareAsync(content: true);
            SyncRightButton.Click += async (_, _) => await SyncAsync(LPpath.Text, RPpath.Text, content: false);
            SyncLeftButton.Click += async (_, _) => await SyncAsync(RPpath.Text, LPpath.Text, content: false);
            SyncRightQuickItem.Click += async (_, _) => await SyncAsync(LPpath.Text, RPpath.Text, content: false);
            SyncRightContentItem.Click += async (_, _) => await SyncAsync(LPpath.Text, RPpath.Text, content: true);
            SyncLeftQuickItem.Click += async (_, _) => await SyncAsync(RPpath.Text, LPpath.Text, content: false);
            SyncLeftContentItem.Click += async (_, _) => await SyncAsync(RPpath.Text, LPpath.Text, content: true);
            SyncBothButton.Click += async (_, _) => await TwoWaySyncAsync(content: false);
            SyncBothQuickItem.Click += async (_, _) => await TwoWaySyncAsync(content: false);
            SyncBothContentItem.Click += async (_, _) => await TwoWaySyncAsync(content: true);

            LPfindButton.Click += (_, _) => OpenSearch("LP");
            RPfindButton.Click += (_, _) => OpenSearch("RP");
            
            RenameRightButton.Click += RenameRightButton_Click;
            RenameLeftButton.Click += RenameLeftButton_Click;
            
            DeleteLeftButton.Click += DeleteLeftButton_Click;
            DeleteRightButton.Click += DeleteRightButton_Click;

            MkDirRightButton.Click += MkDirRightButton_Click;
            MkDirLeftButton.Click += MkDirLeftButton_Click;
            
            ArchiveLeftButton.Click += ArchiveLeftButton_Click;
            ArchiveRightButton.Click += ArchiveRightButton_Click;   
            
            
            LpButton1.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton2.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton3.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton4.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton5.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton6.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton7.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton8.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton9.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton10.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton11.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton12.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton13.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton14.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton15.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton16.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton17.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton18.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton19.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton20.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton21.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton22.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton23.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton24.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton25.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton26.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton27.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton28.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton29.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton30.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton31.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton32.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton33.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton34.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton35.Click += Handle_Lower_Panel_Button_Clicks;
            LpButton36.Click += Handle_Lower_Panel_Button_Clicks;
            
            
            

            #endregion

            #region CheckBox Handlers
            
            ChkShowHidden.IsCheckedChanged += ChkShowHidden_Checked;

            // Sorting is driven by clicking column headers (see GridHeaderClicked wiring below).

            #endregion

            // First run seeds BOOKMARKS.MD with the common folder presets (Home, Root,
            // Desktop, Documents, Pictures) that used to be hardcoded drive-preset buttons.
            SeedDefaultBookmarksIfEmpty();

            #region Pointer Enter/Leave Handlers

            LpButton1.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton2.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton3.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton4.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton5.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton6.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton7.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton8.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton9.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton10.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton11.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton12.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton13.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton14.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton15.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton16.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton17.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton18.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton19.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton20.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton21.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton22.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton23.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton24.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton25.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton26.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton27.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton28.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton29.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton30.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton31.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton32.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton33.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton34.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton35.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;
            LpButton36.PointerEntered += Handle_Lower_Panel_Button_PointerEntered;

            LpButton1.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton2.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton3.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton4.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton5.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton6.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton7.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton8.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton9.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton10.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton11.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton12.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton13.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton14.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton15.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton16.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton17.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton18.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton19.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton20.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton21.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton22.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton23.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton24.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton25.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton26.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton27.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton28.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton29.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton30.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton31.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton32.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton33.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton34.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton35.PointerExited += Handle_Lower_Panel_Button_PointerLeave;
            LpButton36.PointerExited += Handle_Lower_Panel_Button_PointerLeave;

            #endregion
        }

        /// <summary>
        /// Method to handle the Checked event of the ChkShowHidden checkbox. </summary> <param name="sender">The object that raised the event.</param> <param name="e">The RoutedEventArgs containing event data.</param> <returns>Void.</returns>
        /// /
        private void ChkShowHidden_Checked(object? sender, RoutedEventArgs e)
        {
            FileUtility.PopulateFilePanel(LPgrid, LPpath.Text, ChkShowHidden.IsChecked.Value, _lpSort);
            FileUtility.PopulateFilePanel(RPgrid, RPpath.Text, ChkShowHidden.IsChecked.Value, _rpSort);
            RefreshLPGridPostActions();
            RefreshRPGridPostActions();
        }

        /// <summary>
        /// Handles the sort-order radios (Name/Size). Repopulates both panels so the
        /// new sort order is applied immediately, mirroring the Show Hidden toggle.
        /// </summary>
        /// <summary>
        /// Re-sorts a panel by <paramref name="key"/> — toggling direction if it's already the sort
        /// key — and repopulates. Driven by clicking a column header or the header context menu.
        /// </summary>
        private void SetPanelSort(TaiDataGrid grid, SortKey key)
        {
            bool left = ReferenceEquals(grid, LPgrid);
            if (left) _lpSort = _lpSort.Toward(key); else _rpSort = _rpSort.Toward(key);
            ApplyPanelSort(grid);
        }

        /// <summary>Sets a panel's sort to an explicit key + direction (header menu) and repopulates.</summary>
        private void SetPanelSort(TaiDataGrid grid, SortKey key, bool ascending)
        {
            bool left = ReferenceEquals(grid, LPgrid);
            if (left) _lpSort = new SortSpec(key, ascending); else _rpSort = new SortSpec(key, ascending);
            ApplyPanelSort(grid);
        }

        private void ApplyPanelSort(TaiDataGrid grid)
        {
            bool showHidden = ChkShowHidden?.IsChecked ?? false;
            var spec = ReferenceEquals(grid, LPgrid) ? _lpSort : _rpSort;

            // Set the header ▲/▼ indicator before repopulating (the render reads these).
            grid.SortColumnName = ColumnForSortKey(spec.Key);
            grid.SortAscending = spec.Ascending;

            if (ReferenceEquals(grid, LPgrid))
            {
                FileUtility.PopulateFilePanel(LPgrid, LPpath.Text, showHidden, _lpSort);
                RefreshLPGridPostActions();
            }
            else
            {
                FileUtility.PopulateFilePanel(RPgrid, RPpath.Text, showHidden, _rpSort);
                RefreshRPGridPostActions();
            }
        }

        // Columns are referred to by their property name, so hiding one doesn't shift the others.
        private static string? ColumnForSortKey(SortKey key) => key switch
        {
            SortKey.Name => "Name",
            SortKey.Size => "FileSize",
            SortKey.Date => "FileDate",
            _            => null,   // Type has no column → no header indicator
        };

        private static SortKey? SortKeyForColumn(string? column) => column switch
        {
            "Name"     => SortKey.Name,
            "FileSize" => SortKey.Size,
            "FileDate" => SortKey.Date,
            _          => (SortKey?)null,  // Typ/Dirs/Files/Flags aren't sortable via click
        };

        /// <summary>Left-click on a column header: sort that panel by the column (toggle if repeated).</summary>
        private void OnGridHeaderClicked(object? sender, int col)
        {
            if (sender is not TaiDataGrid grid) return;
            var key = SortKeyForColumn(grid.ColumnNameAt(col));
            if (key == null) return;
            SetPanelSort(grid, key.Value);
        }

        /// <summary>
        /// Right-click on a column header: pop a menu to sort by any key (including Type, which has no
        /// column) and to set the direction explicitly. Shown at the pointer.
        /// </summary>
        private void OnGridHeaderRightClicked(object? sender, int col)
        {
            if (sender is not TaiDataGrid grid) return;
            var current = ReferenceEquals(grid, LPgrid) ? _lpSort : _rpSort;

            var flyout = new MenuFlyout();

            MenuItem KeyItem(string label, SortKey key)
            {
                var mi = new MenuItem { Header = (current.Key == key ? "● " : "    ") + label };
                mi.Click += (_, _) => SetPanelSort(grid, key, current.Ascending);
                return mi;
            }
            MenuItem DirItem(string label, bool ascending)
            {
                var mi = new MenuItem { Header = (current.Ascending == ascending ? "● " : "    ") + label };
                mi.Click += (_, _) => SetPanelSort(grid, current.Key, ascending);
                return mi;
            }

            flyout.Items.Add(KeyItem("Sort by Name", SortKey.Name));
            flyout.Items.Add(KeyItem("Sort by Size", SortKey.Size));
            flyout.Items.Add(KeyItem("Sort by Date", SortKey.Date));
            flyout.Items.Add(KeyItem("Sort by Type", SortKey.Type));
            flyout.Items.Add(new Separator());
            flyout.Items.Add(DirItem("Ascending", true));
            flyout.Items.Add(DirItem("Descending", false));

            // Which columns this panel shows; ticking or unticking one applies straight away.
            flyout.Items.Add(new Separator());
            flyout.Items.Add(new MenuItem { Header = "Columns", IsEnabled = false });
            foreach (var item in ColumnMenuItems(grid))
                flyout.Items.Add(item);

            flyout.ShowAt(grid, showAtPointer: true);
        }

        private void ArchiveRightButton_Click(object? sender, RoutedEventArgs e)
        {
            if (sender is Button b) ToolTip.SetIsOpen(b, false);
            CreateArchiveFrom(isLeft: false);
        }

        private void ArchiveLeftButton_Click(object? sender, RoutedEventArgs e)
        {
            if (sender is Button b) ToolTip.SetIsOpen(b, false);
            CreateArchiveFrom(isLeft: true);
        }

        /// <summary>
        /// Opens the Create Archive dialog for a panel's selection. The archive is written into that
        /// panel's folder; the panel (and the other one, if it shows the same folder) is refreshed after.
        /// </summary>
        private async void CreateArchiveFrom(bool isLeft)
        {
            var grid = isLeft ? LPgrid : RPgrid;
            string folder = (isLeft ? LPpath.Text : RPpath.Text) ?? "";

            var selected = grid.SelectedItems.OfType<AFileEntry>()
                               .Where(f => f.Name != ".." && !string.IsNullOrEmpty(f.Name))
                               .ToList();
            if (selected.Count == 0 || string.IsNullOrEmpty(folder))
            {
                var mb = new MessageBox($"Select the files or folders to archive in the {(isLeft ? "left" : "right")} panel first.",
                                        "Selection Required");
                await mb.ShowDialog(this);
                return;
            }

            var dlg = new CreateArchive(folder, selected);
            if (await dlg.ShowDialog<bool>(this))
                RefreshPanel(isLeft, manual: true);
        }

        private void MkDirLeftButton_Click(object? sender, RoutedEventArgs e)
        {
            Button B = (Button)sender;
            ToolTip.SetIsOpen(B,false);
            
            ThePanelSetup PS = new ThePanelSetup(LPgrid, LPpath.Text, RPgrid, RPpath.Text);
            
            CreateFolder CF = new CreateFolder(PS, ChkShowHidden.IsChecked.Value);

            CF.ShowDialog(this);
        }

        private void MkDirRightButton_Click(object? sender, RoutedEventArgs e)
        {
            Button B = (Button)sender;
            ToolTip.SetIsOpen(B,false);
            
            ThePanelSetup PS = new ThePanelSetup(RPgrid, RPpath.Text, LPgrid, LPpath.Text);
            
            CreateFolder CF = new CreateFolder(PS, ChkShowHidden.IsChecked.Value);

            CF.ShowDialog(this);
        }

        private void DeleteRightButton_Click(object? sender, RoutedEventArgs e)
        {
            Button B = (Button)sender;
            ToolTip.SetIsOpen(B,false);
            
            if (RPgrid.SelectedItems.Count == 0)
            {
                MessageBox MB = new MessageBox("You have to have a file selected in the Right panel", "Selection Required");
                MB.ShowDialog(this);
                return;
            }
            
            // Here vwe want to iterate over the selected items and delete them

            DeleteFilesDialog df = new DeleteFilesDialog(RPgrid.SelectedItems, RPpath.Text, RPgrid,
                LPpath.Text, LPgrid, ChkShowHidden.IsChecked.Value);

            df.ShowDialog(this);
        }

        private void DeleteLeftButton_Click(object? sender, RoutedEventArgs e)
        {
            Button B = (Button)sender;
            ToolTip.SetIsOpen(B,false);
            
            if (LPgrid.SelectedItems.Count == 0)
            {
                MessageBox MB = new MessageBox("You have to have a file selected in the Left panel", "Selection Required");
                MB.ShowDialog(this);
                return;
            }
            
            // Here vwe want to iterate over the selected items and delete them

            DeleteFilesDialog df = new DeleteFilesDialog(LPgrid.SelectedItems, LPpath.Text, LPgrid,
                RPpath.Text, RPgrid, ChkShowHidden.IsChecked.Value);

            df.ShowDialog(this); 
        }

        private void AllLeftButton_Click(object? sender, RoutedEventArgs e)
        {
            Button B = (Button)sender;
            ToolTip.SetIsOpen(B,false);
            
            LPgrid.SelectAllFilesOnly();
        }

        private void AllRightButton_Click(object? sender, RoutedEventArgs e)
        {
            Button B = (Button)sender;
            ToolTip.SetIsOpen(B,false);
            
            RPgrid.SelectAllFilesOnly();
        }

        private void Handle_Lower_Panel_Button_PointerLeave(object? sender, PointerEventArgs e)
        {
            //if (_pop != null && _pop.IsVisible )
            //{
            //    _pop.Close();
            //    _pop = null;
            //}
            
            //LastButtonPopupName = "";
            
            KillPop();
        }

        private void KillPop()
        {
            if (_pop != null && _pop.IsVisible )
            {
                _pop.Close();
                _pop = null;
            }
            
            LastButtonPopupName = "";
        }

        private void Handle_Lower_Panel_Button_PointerEntered(object? sender, PointerEventArgs e)
        {
            if (sender is null)
            {
                return;
            }

            Button B = (Button)sender;
            if (LastButtonPopupName == B.Name) return;

            // A label cut short with "…" shows in full on hover, above the button's own tooltip.
            var item = TheButtons.FirstOrDefault(i => string.Equals(i.Bname, B.Name, StringComparison.OrdinalIgnoreCase));
            string? trimmedLabel = B.Content is TextBlock label && IsTrimmed(label) ? label.Text : null;
            string? tip = ButtonBanks.HoverText(trimmedLabel, item?.ToolTip);
            if (tip != null) ShowButtonTip(B, tip);
        }

        /// <summary>True when the TextBlock is showing "…" because its text doesn't fit.</summary>
        private static bool IsTrimmed(TextBlock tb)
            => tb.TextLayout.TextLines.Any(line => line.HasCollapsed);

        private void ShowButtonTip(Button B, string tip)
        {
            LastButtonPopupName = B.Name;
            ToolTip.SetPlacement(B, PlacementMode.Top); // this is a hack to get the tooltip to show up in the right place
            ToolTip.SetHorizontalOffset(B,10.0);
            ToolTip.SetVerticalOffset(B,10.0);
            ToolTip.SetTip(B, tip);
            ToolTip.SetIsOpen(B, true);
        }
        
        private void KillToolTipForItem(Button B)
        {
            LastButtonPopupName = B.Name;
            ToolTip.SetPlacement(B, PlacementMode.Top); // this is a hack to get the tooltip to show up in the right place
            ToolTip.SetHorizontalOffset(B,10.0);
            ToolTip.SetVerticalOffset(B,10.0);
            ToolTip.SetTip(B, "");
            ToolTip.SetIsOpen(B, false);
        }
        
        private void SetToolTipForGridItem(TaiDataGrid grid, AFileEntry item)
        {
            if (LastFileHovered != null && LastFileHovered.Name == item.Name)
            {
                return;
            }
            else 
            {

                ToolTip.SetHorizontalOffset(grid, 10.0);
                ToolTip.SetVerticalOffset(grid, 10.0);
                string tip = (item.Typ ? "Folder: " : "File: ") + item.Name;
                if (item.LinkTarget != null) tip += "\nLink to: " + item.LinkTarget;
                ToolTip.SetTip(grid, tip);

                ToolTip.SetIsOpen(grid, true);

                LastFileHovered = item;
            }
        }
        
        private void RightToLeftButton_Click(object? sender, RoutedEventArgs e)
        {
            Button B = (Button)sender;
            ToolTip.SetIsOpen(B,false);

            LPpath.Text = RPpath.Text;
            LPfilter.Text = "";
            if (LPpath.Text != null)
                if (ChkShowHidden != null)
                    FileUtility.PopulateFilePanel(LPgrid, LPpath.Text, ChkShowHidden.IsChecked.Value, _lpSort);
            RefreshLPGridPostActions();
        }

        private void LeftToRightButton_Click(object? sender, RoutedEventArgs e)
        {
            Button B = (Button)sender;
            ToolTip.SetIsOpen(B,false);

            RPpath.Text = LPpath.Text;
            RPfilter.Text = "";
            if (RPpath.Text != null)
                if (ChkShowHidden != null)
                    FileUtility.PopulateFilePanel(RPgrid, RPpath.Text, ChkShowHidden.IsChecked.Value, _rpSort);
            RefreshRPGridPostActions();
        }

        private string _rpPathBeforeEdit = "";
        private string _lpPathBeforeEdit = "";

        private void RPpath_KeyUp(object? sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                if (!string.IsNullOrEmpty(_rpPathBeforeEdit) && _rpPathBeforeEdit != RPpath.Text)
                    PushHistory(false, _rpPathBeforeEdit);
                RPfilter.Text = "";
                if (RPpath.Text != null)
                    if (ChkShowHidden != null)
                        FileUtility.PopulateFilePanel(RPgrid, RPpath.Text, ChkShowHidden.IsChecked.Value, _rpSort);
                RefreshRPGridPostActions();
                ExitPathEditMode("RP");
            }
            else if (e.Key == Key.Escape)
            {
                ExitPathEditMode("RP");
            }
        }

        private void LPpath_KeyUp(object? sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                if (!string.IsNullOrEmpty(_lpPathBeforeEdit) && _lpPathBeforeEdit != LPpath.Text)
                    PushHistory(true, _lpPathBeforeEdit);
                LPfilter.Text = "";
                if (LPpath.Text != null)
                    if (ChkShowHidden != null)
                        FileUtility.PopulateFilePanel(LPgrid, LPpath.Text, ChkShowHidden.IsChecked.Value, _lpSort);
                RefreshLPGridPostActions();
                ExitPathEditMode("LP");
            }
            else if (e.Key == Key.Escape)
            {
                ExitPathEditMode("LP");
            }
        }

        private void ClearRightButton_Click(object? sender, RoutedEventArgs e)
        {
            Button B = (Button)sender;
            ToolTip.SetIsOpen(B,false);
            
            RPgrid.SelectedItems.Clear();
            RPgrid.ReRender();
        }

        private void ClearLeftButton_Click(object? sender, RoutedEventArgs e)
        {
            Button B = (Button)sender;
            ToolTip.SetIsOpen(B,false);
            
            LPgrid.SelectedItems.Clear();
            LPgrid.ReRender();
        }

        private void Handle_Lower_Panel_Button_Clicks(object? sender, RoutedEventArgs e)
        {
            // This will handle all the lower panel button clicks
            if (sender is null)
            {
                return;
            }
            
            Button B = (Button)sender;
            KillToolTipForItem(B);

            string nm = B.Name;

            var item = TheButtons.FirstOrDefault(i => string.Equals(i.Bname, nm, StringComparison.OrdinalIgnoreCase));
            if (item != null) RunButtonEntry(item);
        }

        /// <summary>Runs a command button's action: one of the built-in %…% actions, or a program with its arguments.</summary>
        internal async void RunButtonEntry(ButtonEntry item)
        {
            if (item.Bcontent.ToUpper().Trim() == "%BUTTONCONFIG%")
            {
                // we need to open the button config window
                OpenButtonEditor();
                return;
            }
            if (item.Bcontent.ToUpper().Trim() == "%DRIVEINFO%")
            {
                DriveInfoDialog DI = new DriveInfoDialog();
                _ = DI.ShowDialog(this);
                return;
            }
            if (item.Bcontent.ToUpper().Trim() == "%RCLONEDIAG%")
            {
                ShowRcloneDiagnostics();
                return;
            }
            if (item.Bcontent.ToUpper().Trim() == "%RCLONECONFIG%")
            {
                ShowRcloneConfig();
                return;
            }
            if (item.Bcontent.ToUpper().Trim() == "%SERVERS%")
            {
                ShowServersDialog();
                return;
            }
            if (item.Bcontent.ToUpper().Trim() == "%SCRIPT%")
            {
                // The arguments are the script itself (; between commands), or the path of a .dori file.
                string text = (item.Bargs ?? "").Trim();
                if (text.EndsWith(".dori", StringComparison.OrdinalIgnoreCase) && File.Exists(text)) text = await File.ReadAllTextAsync(text);
                await RunScriptAsync(text, "on a button");
                return;
            }
            // %ASK% and %ASK:Question% are asked for first; cancelling one runs nothing.
            string bargs = item.Bargs ?? "";
            var questions = ButtonPrompts.Questions(bargs);
            if (questions.Count > 0)
            {
                var answers = new Dictionary<string, string>();
                foreach (var q in questions)
                {
                    string? answer = await new TextPromptDialog("Run " + Path.GetFileName((item.Bcontent ?? "").Trim()), q) { AllowEmpty = true }
                        .ShowDialog<string?>(this);
                    if (answer == null) return;
                    answers[q] = answer;
                }
                bargs = ButtonPrompts.Fill(bargs, answers);
            }
            string newaction = ParseTheArgs(bargs);

            if (newaction != "%ERROR%")
            {
                try
                {
                    if (newaction.Contains(","))
                    {
                        // we have comma seperated arguments so
                        // we need to split them up and pass them
                        // to the process start info one at a time

                        string[] args = newaction.Split(',', StringSplitOptions.RemoveEmptyEntries);

                        foreach (string arg in args)
                        {
                            StartDetachedProcess(item.Bcontent, arg, item.ShellExecute, item.ShowWindow);
                        }
                    }
                    else
                    {
                        StartDetachedProcess(item.Bcontent.Trim(), newaction, item.ShellExecute, item.ShowWindow);
                    }
                }
                catch (Exception ex)
                {
                    ProgressWindow PW = new ProgressWindow();

                    PW.MessageText.Text = "Error: " + ex.Message;

                    _ = PW.ShowDialog(this);
                }
            }
        }
        
        private void StartDetachedProcess(string fileName, string arguments, bool useShellExecute, bool createNoWindow)
        {
            try
            {
                if (Environment.OSVersion.Platform == PlatformID.Unix ||
                    Environment.OSVersion.Platform == PlatformID.MacOSX)
                {
                    // Check if the program exists before attempting to launch
                    if (!File.Exists(fileName))
                    {
                        // Not an absolute path — check if it's on PATH using 'which'
                        var whichInfo = new ProcessStartInfo()
                        {
                            FileName = "/usr/bin/which",
                            Arguments = fileName,
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            CreateNoWindow = true
                        };
                        var whichProc = Process.Start(whichInfo);
                        whichProc?.WaitForExit(3000);
                        if (whichProc == null || whichProc.ExitCode != 0)
                        {
                            MessageBox mb = new MessageBox($"Program not found: {fileName}\nMake sure it is installed and available on your PATH.", "Program Not Found");
                            mb.ShowDialog(this);
                            return;
                        }
                    }

                    // Launch the process directly with proper argument handling
                    // instead of routing through /bin/sh which can mangle arguments
                    var startInfo = new ProcessStartInfo()
                    {
                        FileName = fileName,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    };

                    // Parse arguments respecting quoted strings and add them individually
                    foreach (var arg in SplitArguments(arguments))
                    {
                        startInfo.ArgumentList.Add(arg);
                    }

                    var process = Process.Start(startInfo);
                }
                else // Windows
                {
                    // Check if the program exists before attempting to launch
                    if (!File.Exists(fileName))
                    {
                        // Check if it's on PATH using 'where'
                        var whereInfo = new ProcessStartInfo()
                        {
                            FileName = "where",
                            Arguments = fileName,
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            CreateNoWindow = true
                        };
                        var whereProc = Process.Start(whereInfo);
                        whereProc?.WaitForExit(3000);
                        if (whereProc == null || whereProc.ExitCode != 0)
                        {
                            MessageBox mb = new MessageBox($"Program not found: {fileName}\nMake sure it is installed and available on your PATH.", "Program Not Found");
                            mb.ShowDialog(this);
                            return;
                        }
                    }

                    // On Windows with UseShellExecute, ArgumentList is not supported
                    // so build a properly quoted Arguments string instead
                    var parsedArgs = SplitArguments(arguments);
                    var quotedArgs = string.Join(" ", parsedArgs.Select(a => a.Contains(' ') ? $"\"{a}\"" : a));

                    var startInfo = new ProcessStartInfo()
                    {
                        FileName = fileName,
                        Arguments = quotedArgs,
                        UseShellExecute = true,
                        CreateNoWindow = createNoWindow
                    };

                    var process = Process.Start(startInfo);
                }
            }
            catch (Exception ex)
            {
                MessageBox mb = new MessageBox($"Failed to start process: {fileName}\nError: {ex.Message}", "Error");
                mb.ShowDialog(this);
            }
        }

        private static string QuoteIfNeeded(string path)
        {
            if (path.Contains(' ')) return $"\"{path}\"";
            return path;
        }

        // Session temp dir for archive entries handed to external tools; cleaned up on exit.
        private string _toolTempDir;

        /// <summary>Removes the session temp folder holding archive entries extracted for external tools.</summary>
        private void CleanupToolTemp()
        {
            try
            {
                if (_toolTempDir != null && Directory.Exists(_toolTempDir))
                    Directory.Delete(_toolTempDir, recursive: true);
            }
            catch { /* best-effort cleanup */ }
        }

        /// <summary>
        /// Resolves a selected file into the quoted path string to hand to an external command.
        /// For a normal folder this is the usual "panel path + name". For a file inside an archive
        /// (the panel path is an archive:// URI), the entry is extracted to a session temp file and
        /// that real path is returned instead — external tools can't open archive:// URIs.
        /// Returns "" if an archive entry couldn't be extracted.
        /// </summary>
        private string ResolveFileArgPath(string panelPath, string name)
        {
            if (ArchivePath.IsArchiveUri(panelPath))
            {
                string temp = ExtractArchiveEntryToTemp(panelPath, name);
                return string.IsNullOrEmpty(temp) ? "" : QuoteIfNeeded(temp);
            }
            return QuoteIfNeeded(MakePathEnvSafe(panelPath) + name);
        }

        /// <summary>
        /// Extracts a single archive entry to a session temp folder and returns its real path (or null
        /// on failure). The copy is watched, and when another program saves it DORI offers to put it back
        /// into the archive.
        /// </summary>
        private string? ExtractArchiveEntryToTemp(string panelPath, string name)
        {
            try
            {
                string entryUri = JoinChildPath(panelPath, name);
                var provider = ProviderRegistry.For(entryUri);

                if (_toolTempDir == null)
                    _toolTempDir = Path.Combine(Path.GetTempPath(), "dori-tool-" + Guid.NewGuid().ToString("N").Substring(0, 8));
                Directory.CreateDirectory(_toolTempDir);

                string dest = Path.Combine(_toolTempDir, name);
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                // Taken out again while the program may still have the old copy open: replace it in
                // place, so a save to the old copy is still seen.
                using (var inS = provider.OpenRead(entryUri))
                using (var outS = new FileStream(dest, FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete))
                    inS.CopyTo(outS);
                TrackArchiveCopy(entryUri, dest);

                return dest;
            }
            catch
            {
                return null;
            }
        }

        private static List<string> SplitArguments(string arguments)
        {
            var args = new List<string>();
            if (string.IsNullOrWhiteSpace(arguments)) return args;

            var current = new System.Text.StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < arguments.Length; i++)
            {
                char c = arguments[i];

                if (c == '"' || c == '\'')
                {
                    inQuotes = !inQuotes;
                }
                else if (c == ' ' && !inQuotes)
                {
                    if (current.Length > 0)
                    {
                        args.Add(current.ToString());
                        current.Clear();
                    }
                }
                else
                {
                    current.Append(c);
                }
            }

            if (current.Length > 0)
                args.Add(current.ToString());

            return args;
        }

        private string ParseTheArgs(string bcontent)
        {
            // this will attempt to parse the bcontent string and
            // return the action to be performed

            // Single folder selected in either panel
            if (bcontent.Contains("%FD%"))
            {
                // we are looking for the first folder selected in
                // either the right or left panel

                string PTH = "";

                if ( LPgrid.GetFirstSelectedFolder() != "")
                {
                    // the left grid has a folder selected

                    if (LPpath.Text != null) PTH = QuoteIfNeeded(MakePathEnvSafe(LPpath.Text) + LPgrid.GetFirstSelectedFolder());

                    string ret = bcontent.Replace("%FD%", PTH);

                    return ret;

                }
                else if (RPgrid.GetFirstSelectedFolder() != "")
                {
                    // the right grid has a folder selected

                    if (RPpath.Text != null) PTH = QuoteIfNeeded(MakePathEnvSafe(RPpath.Text) + RPgrid.GetFirstSelectedFolder());

                    string ret = bcontent.Replace("%FD%", PTH);

                    return ret;
                }
                else
                {
                    // neither grid has a folder selected
                    // do nothing
                    ProgressWindow PW =
                    new ProgressWindow("Error",
                    "You have to have at least one Folder selected in either Pane");

                    PW.ShowDialog(this);

                    //PW.Close();

                    return "%ERROR%";
                }
            }

            // Single file selected in either panel
            if (bcontent.Contains("%AF%"))
            {
                string PTH = "";

                if (LPgrid.GetListOfSelectedFiles().Count > 0)
                {
                    // the left grid has some files selected

                    foreach(AFileEntry af in LPgrid.GetListOfSelectedFiles())
                    {
                        PTH += ResolveFileArgPath(LPpath.Text, af.Name) + " ";
                    }

                    string ret = bcontent.Replace("%AF%", PTH);

                    return ret;

                }
                else if (RPgrid.GetListOfSelectedFiles().Count > 0)
                {
                    // the left grid has some files selected

                    foreach (AFileEntry af in RPgrid.GetListOfSelectedFiles())
                    {
                        PTH += ResolveFileArgPath(RPpath.Text, af.Name) + " ";
                    }

                    string ret = bcontent.Replace("%AF%", PTH);

                    return ret;

                }
                else
                {
                    // neither grid has a folder selected
                    // do nothing
                    ProgressWindow PW =
                    new ProgressWindow("Error",
                    "You have to have at least one file selected in either pane");

                    PW.ShowDialog(this);

                    //PW.Close();

                    return "%ERROR%";
                }

            }

            // List of files Selected in either panel Left First
            if (bcontent.Contains("%LAF%"))
            {
                string PTH = "";

                if (LPgrid.GetListOfSelectedFiles().Count > 0)
                {
                    // the left grid has some files selected

                    foreach (AFileEntry af in LPgrid.GetListOfSelectedFiles())
                    {
                        PTH += ResolveFileArgPath(LPpath.Text, af.Name) + ",";
                    }

                    string ret = bcontent.Replace("%LAF%", PTH);

                    return ret;

                }
                else if (RPgrid.GetListOfSelectedFiles().Count > 0)
                {
                    // the left grid has some files selected

                    foreach (AFileEntry af in RPgrid.GetListOfSelectedFiles())
                    {
                        PTH += ResolveFileArgPath(RPpath.Text, af.Name) + ",";
                    }

                    string ret = bcontent.Replace("%LAF%", PTH);

                    return ret;

                }
                else
                {
                    // neither grid has a folder selected
                    // do nothing


                    ProgressWindow PW = 
                        new ProgressWindow("Error", 
                        "You have to have at least one file selected in either pane");

                    PW.ShowDialog(this);

                    //PW.Close();

                    return "%ERROR%";
                }

            }

            // First file in the left panel and first file in the right panel Order is unimportant
            if (bcontent.Contains("%LF1%") && bcontent.Contains("%RF1%"))
            {
                string PTH = "";

                if (LPgrid.GetListOfSelectedFiles().Count > 0 &&
                    RPgrid.GetListOfSelectedFiles().Count > 0)
                {
                    // the left grid has some files selected

                    List<AFileEntry> thelista = LPgrid.GetListOfSelectedFiles();
                    List<AFileEntry> thelistb = RPgrid.GetListOfSelectedFiles();

                    PTH = ResolveFileArgPath(LPpath.Text, thelista[0].Name) + " " + ResolveFileArgPath(RPpath.Text, thelistb[0].Name);

                    string ret = bcontent.Replace("%LF1%", PTH).Replace("%RF1%","");

                    return ret;

                }                
                else
                {
                    // neither grid has a folder selected
                    // do nothing

                    ProgressWindow PW = new ProgressWindow("Error","You have to have a file selected in each panel");

                    PW.ShowDialog(this);

                    //PW.Close();

                    return "%ERROR%";
                }

            }

            // First file in the left panel only
            if (bcontent.Contains("%LF1%"))
            {
                string PTH = "";

                if (LPgrid.GetListOfSelectedFiles().Count > 0)
                {
                    // the left grid has some files selected

                    List<AFileEntry> thelista = LPgrid.GetListOfSelectedFiles();

                    PTH = ResolveFileArgPath(LPpath.Text, thelista[0].Name);

                    string ret = bcontent.Replace("%LF1%", PTH);

                    return ret;

                }
                else
                {
                    // neither grid has a folder selected
                    // do nothing

                    ProgressWindow PW = new ProgressWindow("Error", "You have to have a file selected in the left panel");

                    PW.ShowDialog(this);

                    //PW.Close();

                    return "%ERROR%";
                }

            }

            // First file in the right panel only
            if (bcontent.Contains("%RF1%"))
            {
                string PTH = "";

                if (RPgrid.GetListOfSelectedFiles().Count > 0)
                {
                    // the left grid has some files selected

                    List<AFileEntry> thelista = RPgrid.GetListOfSelectedFiles();

                    PTH = ResolveFileArgPath(RPpath.Text, thelista[0].Name);

                    string ret = bcontent.Replace("%RF1%", PTH);

                    return ret;

                }
                else
                {
                    // neither grid has a folder selected
                    // do nothing

                    ProgressWindow PW = new ProgressWindow("Error", "You have to have a file selected in the right panel");

                    PW.ShowDialog(this);

                    //PW.Close();

                    return "%ERROR%";
                }

            }
            
            // List of Files selected in the right panel
            if (bcontent.Contains("%RPAF%"))
            {
                string PTH = "";

                if (RPgrid.GetListOfSelectedFiles().Count > 0)
                {
                    // the left grid has some files selected

                    foreach (AFileEntry af in RPgrid.GetListOfSelectedFiles())
                    {
                        PTH += ResolveFileArgPath(RPpath.Text, af.Name) + ",";
                    }

                    string ret = bcontent.Replace("%RPAF%", PTH);

                    return ret;

                }
                else
                {
                    // neither grid has a folder selected
                    // do nothing

                    ProgressWindow PW = new ProgressWindow("Error", "You have to have at least one file selected in the right panel");

                    PW.ShowDialog(this);

                    //PW.Close();

                    return "%ERROR%";
                }

            }
            
            // List of files selected in the left panel
            if (bcontent.Contains("%LPAF%"))
            {
                string PTH = "";

                if (LPgrid.GetListOfSelectedFiles().Count > 0)
                {
                    // the left grid has some files selected

                    foreach (AFileEntry af in LPgrid.GetListOfSelectedFiles())
                    {
                        PTH += ResolveFileArgPath(LPpath.Text, af.Name) + ",";
                    }

                    string ret = bcontent.Replace("%LPAF%", PTH);

                    return ret;

                }
                else
                {
                    // neither grid has a folder selected
                    // do nothing

                    ProgressWindow PW = new ProgressWindow("Error", "You have to have at least one file selected in the left panel");

                    PW.ShowDialog(this);

                    //PW.Close();

                    return "%ERROR%";
                }

            }
            
            // Path to the files shown in the left panel
            if (bcontent.Contains("%LPATH%"))
            {
                string ret = bcontent.Replace("%LPATH%", QuoteIfNeeded(MakePathEnvSafe(LPpath.Text)));

                return ret;
            }

            // Path to the files shown in the right panel
            if (bcontent.Contains("%RPATH%"))
            {
                string ret = bcontent.Replace("%RPATH%", QuoteIfNeeded(MakePathEnvSafe(RPpath.Text)));

                return ret;
            }   
            
            
            
            return bcontent;
        }

        private void SwapButton_Click(object? sender, RoutedEventArgs e)
        {
            Button B = (Button)sender;
            ToolTip.SetIsOpen(B,false);
            
            var p1 = LPpath.Text;
            var p2 = RPpath.Text;

            LPpath.Text = p2; 
            RPpath.Text = p1;

            RefreshLPGrid();
            RefreshRPGrid();
        }

        private void RPgrid_GridItemClick(object? sender, GridHoverItem e)
        {
            // If there are any selected items in the Left Grid Deselect them

            //LPgrid.SelectedItems.Clear();
            //LPgrid.ReRender();
        }

        private void LPgrid_GridItemClick(object? sender, GridHoverItem e)
        {
            // If there are any selected items in the Right Grid Deselect them

            //RPgrid.SelectedItems.Clear();
            //RPgrid.ReRender();
        }

        private async void MoveRightButton_Click(object? sender, RoutedEventArgs e)
        {
            Button B = (Button)sender;
            ToolTip.SetIsOpen(B, false);

            await RunPanelTransferAsync(LPgrid.SelectedItems, LPpath.Text, RPpath.Text, move: true);
        }

        /// <summary>
        /// Builds a transfer batch from the selected entries, does the up-front reachability and
        /// overwrite checks, then enqueues it on the app-wide <see cref="OperationQueue"/> and raises
        /// the floating <see cref="OperationsWindow"/>. The transfer runs in the background (the UI
        /// stays responsive and further transfers can be queued); each panel is refreshed when its
        /// operation finishes.
        /// </summary>
        private async Task RunPanelTransferAsync(IList<object> selected, string sourcePathRaw, string targetPathRaw, bool move)
        {
            if (selected == null || selected.Count == 0) return;

            // Only some archive formats can be written: say so up front rather than failing partway.
            // (Copying into a .zip/.tar/.tar.gz, and extracting out of any archive, continue below.)
            if (ArchivePath.IsArchiveUri(targetPathRaw) &&
                ArchiveEditor.WhyReadOnly(ArchivePath.Parse(targetPathRaw).ArchiveFsPath) is { } readOnly)
            {
                await new MessageBox(readOnly, "Archive is read-only").ShowDialog(this);
                return;
            }
            if (move && ArchivePath.IsArchiveUri(sourcePathRaw) &&
                ArchiveEditor.WhyReadOnly(ArchivePath.Parse(sourcePathRaw).ArchiveFsPath) is { } cantRemove)
            {
                await new MessageBox(cantRemove + "\n\nCopy the files out instead of moving them.", "Archive is read-only").ShowDialog(this);
                return;
            }

            // CollapseSeparators (not a blind Replace of @"\\") so a UNC destination survives —
            // collapsing \\SERVER\SHARE to \SERVER\SHARE makes Windows resolve it against the current
            // drive, and the copy then silently lands in C:\SERVER\SHARE instead of on the server.
            string spath = AppendSeparator(FileUtility.CollapseSeparators(sourcePathRaw));
            string tpath = AppendSeparator(FileUtility.CollapseSeparators(targetPathRaw));

            var items = new List<TransferItem>();
            foreach (var obj in selected)
            {
                if (obj is not AFileEntry item) continue;
                string source = spath + item.Name;
                string targetPath = tpath + item.Name;
                items.Add(new TransferItem(source, tpath, targetPath, item.Typ));
            }
            if (items.Count == 0) return;

            // The destination is a folder the panel is already showing, so it must exist. If it
            // doesn't, the path is malformed (an unreachable share, a stale mount) and the copy
            // would otherwise CreateDirectory its way to "success" somewhere it was never meant to
            // write. Bail out and say so instead. Local provider only — a remote existence probe can
            // false-negative on a slow backend, and blocking a valid cloud transfer is worse.
            var targetProvider = ProviderRegistry.For(tpath);
            if (!targetProvider.IsRemote && !targetProvider.DirectoryExists(tpath))
            {
                await new MessageBox(
                    $"The destination folder is not reachable:\n\n{tpath}\n\n" +
                    "Nothing was copied. If this is a network share, check that it is still mounted and that the path is correct.",
                    "Destination unavailable").ShowDialog(this);
                return;
            }

            // Find items whose target already exists and let the user resolve each collision
            // (Skip / Overwrite / Keep both). The scan hits the network for cloud targets, so run it
            // off the UI thread. With no conflicts the transfer proceeds straight to the queue.
            var conflicts = await Task.Run(() => ConflictScanner.Scan(items));
            var finalItems = (IReadOnlyList<TransferItem>)items;
            var overwritten = new HashSet<string>(StringComparer.Ordinal);
            if (conflicts.Count > 0)
            {
                var dlg = new ConflictResolutionDialog(conflicts);
                if (!await dlg.ShowDialog<bool>(this)) return;   // cancelled — nothing happens
                finalItems = ConflictResolver.ApplyResolutions(items, dlg.Decisions);
                if (finalItems.Count == 0) return;               // everything was skipped

                // Items still aimed at a path that already existed are overwrites (or folder merges);
                // undo leaves those alone. "Keep both" items were renamed, so they aren't in this set.
                var conflictTargets = new HashSet<string>(conflicts.Select(c => c.Item.TargetPath), StringComparer.Ordinal);
                foreach (var fi in finalItems)
                    if (conflictTargets.Contains(fi.TargetPath)) overwritten.Add(fi.TargetPath);

                // A user-typed "Keep both" name could collide with another item in the batch, which
                // would make two items resolve to the same destination (silent data loss). Refuse
                // rather than clobber; the suggested names never collide, so this only trips on manual edits.
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var dup = finalItems.FirstOrDefault(fi => !seen.Add(fi.TargetPath));
                if (dup != null)
                {
                    await new MessageBox(
                        $"Two items would end up with the same name at the destination:\n\n{ConflictResolver.LeafOf(dup.TargetPath)}\n\n" +
                        "Give them different names and try again — nothing was transferred.",
                        "Duplicate name").ShowDialog(this);
                    return;
                }
            }

            // Enqueue the (possibly rewritten) batch and show the (non-modal) operations window. The
            // transfer runs in the background so the UI stays live and transfers can be stacked.
            string title = BuildTransferTitle(move, finalItems.Count, targetPathRaw);
            // Into an archive, or moving out of one: change each archive in one rewrite.
            var op = FileOperation.NeedsArchiveTransfer(move, finalItems)
                ? FileOperation.ArchiveTransfer(move, finalItems, title, tpath)
                : FileOperation.Transfer(move, finalItems, title, tpath);

            // Refresh both panels when the operation (or a retry of it) finishes: the source shrinks
            // on a move, the destination grows. A failure is shown inline in the operations window;
            // re-raise it so the red status is visible even if the user had closed the window.
            // A move is recorded for undo — what actually moved, even if it stopped partway.
            op.AfterFinish = done => Dispatcher.UIThread.Post(() =>
            {
                RefreshLPGrid();
                RefreshRPGrid();
                if (done.Status == OperationStatus.Failed)
                    OperationsWindow.ShowSingleton(this);
                if (move) RecordMoveForUndo(spath, done.Items, overwritten);
            });

            OperationQueue.Instance.Enqueue(op);
            OperationsWindow.ShowSingleton(this);

        }

        private static string BuildTransferTitle(bool move, int count, string targetDisplay)
        {
            string verb = move ? "Moving" : "Copying";
            string what = count == 1 ? "1 item" : $"{count} items";
            string dest = (targetDisplay ?? "").TrimEnd('/', '\\');
            return $"{verb} {what} → {dest}";
        }

        private static string AppendSeparator(string p)
        {
            // cloud://, sftp:// and archive:// paths use '/' on every system, Windows included.
            if (Environment.OSVersion.Platform == PlatformID.Win32NT && !p.Contains("://"))
                return p.EndsWith(@"\") ? p : p + @"\";
            return p.EndsWith("/") ? p : p + "/";
        }

        /// <summary>
        /// Compares the two panels by entry name and color-codes each row (green = only here,
        /// blue = newer, gray = older, khaki = same time but different size). Clicking again clears.
        /// </summary>
        private async void CompareButton_Click(object? sender, RoutedEventArgs e)
        {
            if (sender is Button b) ToolTip.SetIsOpen(b, false);

            // Left-click toggles the default (quick) compare on/off.
            if (_comparing) { ClearCompare(); return; }
            await RunCompareAsync(content: false);
        }

        private void ClearCompare()
        {
            LPgrid.ClearCompareStates();
            RPgrid.ClearCompareStates();
            _comparing = false;
            RunDeferredWatchRefreshes();
        }

        /// <summary>
        /// Runs a recursive compare between the two panels and marks the rows. <paramref name="content"/>
        /// selects hash/content comparison (slower) instead of the quick name/size/time comparison.
        /// </summary>
        private async Task RunCompareAsync(bool content)
        {
            ClearCompare();

            string lp = LPpath.Text ?? "";
            string rp = RPpath.Text ?? "";
            if (string.IsNullOrEmpty(lp) || string.IsNullOrEmpty(rp)) return;

            // Recursive (and especially content/cloud) compare can take a while; run it behind a modal
            // busy dialog with an animated bar, a live "current folder" line, and a Cancel button.
            var dlg = new CompareBusyDialog(lp, rp, recursive: true, content: content);
            await dlg.ShowDialog(this);

            if (dlg.Canceled) return;
            if (dlg.Error != null)
            {
                await new MessageBox($"Compare failed: {dlg.Error.Message}", "Error").ShowDialog(this);
                return;
            }
            if (dlg.Result is null) return;

            LPgrid.SetCompareStates(dlg.Result.Left);
            RPgrid.SetCompareStates(dlg.Result.Right);
            _comparing = true;
        }

        /// <summary>
        /// One-way sync: copies new, newer, and changed items from the source folder to the
        /// destination (never overwrites a newer destination file). With the mirror option, also
        /// deletes items that exist only in the destination. Reuses the transfer progress dialog
        /// and works for local and cloud paths alike.
        /// </summary>
        private async Task SyncAsync(string sourcePathRaw, string destPathRaw, bool content = false)
        {
            string src = sourcePathRaw ?? "";
            string dst = destPathRaw ?? "";
            if (string.IsNullOrEmpty(src) || string.IsNullOrEmpty(dst)) return;

            DirectoryComparer.SyncPlan plan;
            try
            {
                plan = await Task.Run(() => DirectoryComparer.PlanSync(src, dst, content));
            }
            catch (Exception ex)
            {
                await new MessageBox($"Compare failed: {ex.Message}", "Error").ShowDialog(this);
                return;
            }

            if (plan.Copies.Count == 0 && plan.Deletes.Count == 0)
            {
                await new MessageBox("The destination is already up to date.", "Sync").ShowDialog(this);
                return;
            }

            var summary = $"Sync from\n{src}\nto\n{dst}\n\nCopy {plan.Copies.Count} new/newer/changed item(s).";
            var dlg = new SyncOptionsDialog(summary, plan.Deletes.Count);
            if (!await dlg.ShowDialog<bool>(this)) return;

            // Enqueue the work on the shared operations queue: mirror-deletes first, then the copies.
            // Concurrency is 1 and the queue is FIFO, so the deletes finish before the copies start —
            // preserving sync's delete-then-copy order. Both run in the background with live progress;
            // any failures are shown inline in the operations window.
            string dstLabel = dst.TrimEnd('/', '\\');
            var ops = new List<FileOperation>();
            if (dlg.DeleteExtras && plan.Deletes.Count > 0)
                ops.Add(FileOperation.DeleteBatch(plan.Deletes, useTrash: false,
                    $"Sync: removing {plan.Deletes.Count} extra item(s) in {dstLabel}"));
            if (plan.Copies.Count > 0)
                ops.Add(FileOperation.Transfer(false, plan.Copies,
                    $"Sync: copying {plan.Copies.Count} item(s) → {dstLabel}", dst));
            if (ops.Count == 0) return;

            EnqueueSequenceAndRefresh(ops);
        }

        /// <summary>
        /// Two-way "newer wins" merge: copies the newer version of each file to both panels (and any
        /// item missing on one side to the other), recursively. Never deletes; same-timestamp/different
        /// content files are left as conflicts. <paramref name="content"/> uses hashes to skip identical files.
        /// </summary>
        private async Task TwoWaySyncAsync(bool content)
        {
            string lp = LPpath.Text ?? "";
            string rp = RPpath.Text ?? "";
            if (string.IsNullOrEmpty(lp) || string.IsNullOrEmpty(rp)) return;

            DirectoryComparer.TwoWayPlan plan;
            try
            {
                plan = await Task.Run(() => DirectoryComparer.PlanTwoWay(lp, rp, content));
            }
            catch (Exception ex)
            {
                await new MessageBox($"Compare failed: {ex.Message}", "Error").ShowDialog(this);
                return;
            }

            if (plan.Copies.Count == 0)
            {
                await new MessageBox("Both panels are already in sync.", "Sync").ShowDialog(this);
                return;
            }

            var summary = $"Two-way sync (newer wins) between\n{lp}\nand\n{rp}\n\n" +
                          $"Copy {plan.ToRight} item(s) →  and  {plan.ToLeft} item(s) ←.\nNothing is deleted.";
            var dlg = new SyncOptionsDialog(summary, 0);
            if (!await dlg.ShowDialog<bool>(this)) return;

            var op = FileOperation.Transfer(false, plan.Copies,
                $"Two-way sync: copying {plan.Copies.Count} item(s)");
            EnqueueSequenceAndRefresh(new List<FileOperation> { op });
        }

        /// <summary>
        /// Enqueues one or more operations (in order) and shows the operations window. Both panels
        /// are refreshed as each operation (or a retry of it) finishes, and the window is raised
        /// again if one fails.
        /// </summary>
        private void EnqueueSequenceAndRefresh(IReadOnlyList<FileOperation> ops)
        {
            if (ops.Count == 0) return;

            foreach (var o in ops)
            {
                o.AfterFinish = done => Dispatcher.UIThread.Post(() =>
                {
                    RefreshLPGrid();
                    RefreshRPGrid();
                    if (done.Status == OperationStatus.Failed)
                        OperationsWindow.ShowSingleton(this);
                });
                OperationQueue.Instance.Enqueue(o);
            }
            OperationsWindow.ShowSingleton(this);
        }

        private string MakePathEnvSafe(string path)
        {
            string result = FileUtility.CollapseSeparators(path);

            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            {
                result = result.Replace(@"/", @"\");
                
                if (!result.EndsWith(@"\"))
                {
                    result += @"\\";

                }
                               
            }
            else if (Environment.OSVersion.Platform == PlatformID.Unix || Environment.OSVersion.Platform == PlatformID.MacOSX)
            {
                if (!result.EndsWith(@"/"))
                {
                    result += @"/";

                }
                
            }

            return result;

        }

        private async void MoveLeftButton_Click(object? sender, RoutedEventArgs e)
        {
            Button B = (Button)sender;
            ToolTip.SetIsOpen(B, false);

            await RunPanelTransferAsync(RPgrid.SelectedItems, RPpath.Text, LPpath.Text, move: true);
        }

        private async void CopyRightButton_Click(object? sender, RoutedEventArgs e)
        {
            Button B = (Button)sender;
            ToolTip.SetIsOpen(B, false);

            await RunPanelTransferAsync(LPgrid.SelectedItems, LPpath.Text, RPpath.Text, move: false);
        }

        private async void CopyLeftButton_Click(object? sender, RoutedEventArgs e)
        {
            Button B = (Button)sender;
            ToolTip.SetIsOpen(B, false);

            await RunPanelTransferAsync(RPgrid.SelectedItems, RPpath.Text, LPpath.Text, move: false);
        }

        private Bitmap LoadImage(string base64)
        {
            byte[] bytes = Convert.FromBase64String(base64);

            using (var memoryStream = new MemoryStream(bytes))
            {
                return Bitmap.DecodeToWidth(memoryStream, 32);
            }
        }

        /// <summary>
        /// Dispatches a keyboard file verb to the same handler as the corresponding toolbar button.
        /// The panel that raised the event (<paramref name="sender"/>) is the active/source panel:
        /// Copy/Move go from it to the other panel; Rename/New Folder/Delete act on it. Each target
        /// handler validates its own selection, so no selection guard is needed here. The real button
        /// control is passed as sender because those handlers cast it to close their tooltip.
        /// </summary>
        private void OnPanelVerbRequested(object? sender, GridVerb verb)
        {
            bool left = ReferenceEquals(sender, LPgrid);
            var e = new RoutedEventArgs();

            switch (verb)
            {
                case GridVerb.Rename:
                    if (left) RenameLeftButton_Click(RenameLeftButton, e);
                    else RenameRightButton_Click(RenameRightButton, e);
                    break;
                case GridVerb.Copy:      // from the active panel into the other
                    if (left) CopyRightButton_Click(CopyRightButton, e);
                    else CopyLeftButton_Click(CopyLeftButton, e);
                    break;
                case GridVerb.Move:      // from the active panel into the other
                    if (left) MoveRightButton_Click(MoveRightButton, e);
                    else MoveLeftButton_Click(MoveLeftButton, e);
                    break;
                case GridVerb.NewFolder:
                    if (left) MkDirLeftButton_Click(MkDirLeftButton, e);
                    else MkDirRightButton_Click(MkDirRightButton, e);
                    break;
                case GridVerb.Delete:
                    if (left) DeleteLeftButton_Click(DeleteLeftButton, e);
                    else DeleteRightButton_Click(DeleteRightButton, e);
                    break;
                case GridVerb.View:
                    ViewActivePanelFile(left ? LPgrid : RPgrid, left ? LPpath.Text : RPpath.Text);
                    break;
                case GridVerb.PreviewToggle:
                    TogglePreviewFollow(left);
                    break;
                case GridVerb.Refresh:
                    RefreshPanel(left, manual: true);
                    break;
                case GridVerb.Undo:
                    UndoLast();
                    break;
                case GridVerb.Checksums:
                    OpenChecksums(left);
                    break;
                case GridVerb.RecentFolders:
                    ShowRecentFolders(left);
                    break;
                case GridVerb.GoToLinkTarget:
                    GoToLinkTarget(left);
                    break;
                case GridVerb.MakeLink:
                    MakeLinksInOtherPanel(left);
                    break;
                case GridVerb.NextButtonBank:
                    StepButtonBank(+1);
                    break;
                case GridVerb.PreviousButtonBank:
                    StepButtonBank(-1);
                    break;
                case GridVerb.CompareFiles:
                    OpenFileCompare(left);
                    break;
                case GridVerb.FlatView:
                    ToggleFlatView(left);
                    break;
                case GridVerb.FindDuplicates:
                    OpenDuplicates(left);
                    break;
                case GridVerb.SavedFilters:
                    ShowSavedFilters(left);
                    break;
                case GridVerb.CommandPalette:
                    OpenCommandPalette();
                    break;
                case GridVerb.SetAttributes:
                    OpenSetAttributes(left);
                    break;
                case GridVerb.DiskUsage:
                    OpenDiskUsage(left);
                    break;
                case GridVerb.EditLabels:
                    EditLabels(left);
                    break;
                case GridVerb.ImageTools:
                    OpenImageTools(left);
                    break;
                case GridVerb.SplitFile:
                    SplitPickedFile(left);
                    break;
                case GridVerb.JoinFiles:
                    JoinPickedPieces(left);
                    break;
                case GridVerb.SyncBrowse:
                    ToggleSyncBrowse();
                    break;
                case GridVerb.CopyToClipboard:
                    CopyFilesToClipboard(left, cut: false);
                    break;
                case GridVerb.CutToClipboard:
                    CopyFilesToClipboard(left, cut: true);
                    break;
                case GridVerb.PasteFromClipboard:
                    PasteFilesFromClipboard(left);
                    break;
                case GridVerb.FolderSizes:
                    CalculatePickedFolderSizes(left);
                    break;
                case GridVerb.ExportListing:
                    ExportListing(left);
                    break;
                case GridVerb.FolderRules:
                    OpenFolderRules(left);
                    break;
                case GridVerb.Catalogues:
                    OpenCatalogues(left);
                    break;
                case GridVerb.SecureDelete:
                    SecureDeletePicked(left);
                    break;
                case GridVerb.GoToFolder:
                    OpenGoToFolder(left);
                    break;
                case >= GridVerb.Bookmark1 and <= GridVerb.Bookmark9:
                    GoToBookmark(left, verb - GridVerb.Bookmark1 + 1);
                    break;
                case GridVerb.CommandLine:
                    FocusCommandLine(left);
                    break;
                case GridVerb.FolderTree:
                    ToggleFolderTree(left);
                    break;
                case GridVerb.SyncJobs:
                    OpenSyncJobs(left);
                    break;
                case GridVerb.ReplaceInFiles:
                    OpenReplaceInFiles(left);
                    break;
                case GridVerb.Trash:
                    OpenTrash(left);
                    break;
                case GridVerb.Slideshow:
                    StartSlideshowFromPanel(left);
                    break;
                case GridVerb.HexEditor:
                    OpenHexEditorForPanel(left);
                    break;
                case GridVerb.MediaTools:
                    OpenMediaTools(left);
                    break;
                case GridVerb.Devices:
                    OpenDevices();
                    break;
                case GridVerb.ConnectServer:
                    OpenConnectServer(left);
                    break;
                case GridVerb.LinuxServers:
                    ShowServersDialog();
                    break;
                case GridVerb.DesktopIntegration:
                    new DesktopIntegrationWindow().ShowDialog(this);
                    break;
                case GridVerb.CheckUpdates:
                    new UpdateWindow().ShowDialog(this);
                    break;
                case GridVerb.SystemTags:
                    ToggleSystemTags();
                    break;
                case GridVerb.RunScript: OpenRunScript(); break;
                case GridVerb.PreviousVersions: OpenPreviousVersions(left); break;
                case GridVerb.SimilarPhotos: OpenSimilarPhotos(left); break;
                case GridVerb.PhotoPrivacy: OpenPhotoPrivacy(left); break;
                case GridVerb.PdfTools: OpenPdfTools(left); break;
                case GridVerb.ExtractHere: ExtractArchiveHere(left); break;
                case GridVerb.TestArchive: TestArchive(left); break;
                case GridVerb.AdminDelete: RunAsAdministrator(left, ElevatedAction.Delete); break;
                case GridVerb.AdminCopy: RunAsAdministrator(left, ElevatedAction.Copy); break;
                case GridVerb.AdminMove: RunAsAdministrator(left, ElevatedAction.Move); break;
                case GridVerb.AdminRename: RunAsAdministrator(left, ElevatedAction.Rename); break;
                case GridVerb.AdminNewFolder: RunAsAdministrator(left, ElevatedAction.NewFolder); break;
                case GridVerb.CopyShareLink: CopyShareLink(left); break;
                case GridVerb.Settings: OpenSettings(); break;
            }
        }

        /// <summary>
        /// Opens the text/hex viewer for the given panel's current file — the keyboard cursor row if
        /// it's a file, otherwise the first selected file. No-op if neither is a file.
        /// </summary>
        private void ViewActivePanelFile(TaiDataGrid grid, string panelPath)
        {
            AFileEntry target = grid.CursorItem as AFileEntry;
            if (target == null || target.Typ)
            {
                foreach (var f in grid.GetListOfSelectedFiles()) { target = f; break; }
            }
            if (target == null || target.Typ) return;

            OpenFileViewer(panelPath, target.Name);
        }

        /// <summary>Context-menu "View" on a specific right-clicked file.</summary>
        private void Handle_ViewFile(object? sender, GridHoverItem e)
        {
            if (e?.ItemUnderMouse is not AFileEntry af || af.Typ) return;
            string panelPath = ReferenceEquals(sender, LPgrid) ? LPpath.Text : RPpath.Text;
            OpenFileViewer(panelPath, af.Name);
        }

        /// <summary>
        /// Opens the <see cref="FileViewer"/> for a file addressed by its panel folder + name. The
        /// path is resolved through the provider layer, so files inside archives view fine too.
        /// </summary>
        private void OpenFileViewer(string panelPath, string fileName)
        {
            if (string.IsNullOrEmpty(panelPath) || string.IsNullOrEmpty(fileName)) return;
            string fullPath = JoinChildPath(panelPath, fileName);
            var viewer = new FileViewer(fullPath, fileName);
            viewer.Saved += _ => RefreshPanelsShowing(panelPath);
            WireViewer(viewer, panelPath);
            viewer.Show(this);
        }

        /// <summary>
        /// Opens an image in the integrated viewer, and reports whether it did — so a double-click
        /// handler can stop there instead of also handing the file to the OS. Honours the
        /// &lt;UseIntegratedImageViewer&gt; setting; off by default, in which case images keep going
        /// to the system default application as before.
        /// </summary>
        /// <remarks>
        /// Uses <see cref="FileViewer"/> rather than a separate image window. It already renders
        /// whatever <c>PreviewRegistry</c> returns — including images — so a dedicated image window
        /// would be a second copy of the same loading, sizing and error handling, free to drift out
        /// of step with this one. Same reason the F3 viewer and the F9 preview share it.
        /// </remarks>
        private bool TryOpenIntegratedImageViewer(string panelPath, AFileEntry? entry)
        {
            if (!UseIntegratedImageViewer) return false;
            if (entry == null || entry.Typ) return false;
            if (string.IsNullOrEmpty(panelPath)) return false;
            if (!FileExtensionIsImage(entry.Name)) return false;

            // JoinChildPath keeps archive:// and cloud paths intact, and the viewer reads through
            // the provider layer, so an image inside a ZIP opens the same as one on disk.
            OpenFileViewer(panelPath, entry.Name);
            return true;
        }

        #region Preview window

        // A single FileViewer, opened with F9, that re-points itself at whatever the panel cursor
        // lands on. It is a window rather than a docked pane so that showing a preview costs the
        // file grids no space and needs no change to their manual pixel sizing (see
        // MainWindowGridContainer_SizeChanged).

        /// <summary>The live preview window, or null when it is closed. Only ever one exists.</summary>
        private FileViewer? _previewViewer;

        /// <summary>Debounce timer for preview refreshes; created on first use.</summary>
        private DispatcherTimer? _previewTimer;

        /// <summary>Which panel the preview is currently following.</summary>
        private bool _previewFromLeft = true;

        /// <summary>F9: opens the preview window, or closes it if it is already open.</summary>
        private void TogglePreviewFollow(bool left)
        {
            if (_previewViewer != null)
            {
                _previewViewer.Close();          // the Closed handler clears the field
                return;
            }

            _previewFromLeft = left;

            _previewViewer = new FileViewer
            {
                FollowSelection = true,
                ShowActivated = false,
                ShowInTaskbar = false,
                Width = AppOptions.PreviewWidth,
                Height = AppOptions.PreviewHeight,

                // A saved position only takes effect under Manual; the XAML default centres the
                // window on its owner, which is the right behaviour the first time it is opened.
                WindowStartupLocation = AppOptions.PreviewX.HasValue && AppOptions.PreviewY.HasValue
                    ? WindowStartupLocation.Manual
                    : WindowStartupLocation.CenterOwner,
            };
            // Capture on Closing, not Closed: by the time Closed fires the platform window is gone
            // and Position reads (0,0), which would persist a bogus top-left placement every time
            // the preview is dismissed before the app itself is closed.
            _previewViewer.Closing += (_, _) => CapturePreviewSize();

            _previewViewer.Closed += (_, _) =>
            {
                _previewViewer = null;
                _previewTimer?.Stop();
            };

            // Owned, not Topmost: stays above MainWindow and closes with it, without floating over
            // unrelated applications.
            _previewViewer.Show(this);

            // After Show: the platform window has to exist before it can be positioned.
            RestorePreviewPosition();

            // ShowActivated = false is advisory and several window managers ignore it, focusing a
            // newly mapped window regardless - which would leave the arrow keys driving the preview
            // instead of the panel. Measured doing exactly that on Hyprland/XWayland. Taking focus
            // back explicitly is what actually keeps the keyboard in the file grid.
            Activate();
            (left ? LPgrid : RPgrid).Focus();

            RefreshPreviewNow();
        }

        /// <summary>
        /// Debounces preview refreshes. Holding an arrow key fires a selection change per row; only
        /// the last one in a burst should actually read a file.
        /// </summary>
        private void SchedulePreviewRefresh()
        {
            if (_previewViewer == null) return;

            if (_previewTimer == null)
            {
                _previewTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
                _previewTimer.Tick += (_, _) =>
                {
                    _previewTimer!.Stop();
                    RefreshPreviewNow();
                };
            }

            _previewTimer.Stop();                // restart the window on every change
            _previewTimer.Start();
        }

        /// <summary>Points the preview window at the tracked panel's cursor row.</summary>
        private void RefreshPreviewNow()
        {
            if (_previewViewer == null) return;

            var grid = _previewFromLeft ? LPgrid : RPgrid;
            string panelPath = _previewFromLeft ? LPpath.Text : RPpath.Text;
            if (string.IsNullOrEmpty(panelPath)) return;

            if (grid.CursorItem is not AFileEntry entry)
            {
                _previewViewer.ShowMessage("No selection");
                return;
            }
            if (entry.Typ)
            {
                _previewViewer.ShowMessage(entry.Name, "Folder - nothing to preview.");
                return;
            }

            string fullPath = JoinChildPath(panelPath, entry.Name);

            // Never auto-read across the network on a cursor move: arrow-keying through a cloud
            // folder would otherwise download every file it passes over.
            if (ProviderRegistry.For(fullPath).IsRemote)
            {
                _previewViewer.ShowMessage(entry.Name, "Remote file - press F3 to open it in the viewer.");
                return;
            }

            _previewViewer.LoadFrom(fullPath, entry.Name);
        }

        /// <summary>
        /// Records the preview window's current size and position into <see cref="AppOptions"/>.
        ///
        /// <para>Reads <see cref="Visual.Bounds"/> rather than Width/Height: those are the values
        /// *we* set when opening the window and go stale the moment the window manager resizes it,
        /// which is exactly the case worth remembering. Absurd sizes are ignored so a window left
        /// collapsed by a tiling compositor cannot poison the saved value; the position is always
        /// taken, since it is validated against the available screens when it is used again.</para>
        /// </summary>
        private void CapturePreviewSize()
        {
            if (_previewViewer == null) return;

            // A closed window reports Position (0,0) and an empty Bounds; recording that would
            // overwrite a good saved placement with a meaningless one.
            if (!_previewViewer.IsVisible) return;

            double w = _previewViewer.Bounds.Width;
            double h = _previewViewer.Bounds.Height;
            if (w >= 200 && h >= 150)
            {
                AppOptions.PreviewWidth = w;
                AppOptions.PreviewHeight = h;
            }

            var pos = _previewViewer.Position;
            AppOptions.PreviewX = pos.X;
            AppOptions.PreviewY = pos.Y;
        }

        /// <summary>
        /// Moves the preview window to its saved position, clamped onto a screen that actually
        /// exists.
        ///
        /// <para>The clamp matters because monitors come and go: a window last closed on a second
        /// display would otherwise reopen at coordinates that are now nowhere, leaving it invisible
        /// and — on a compositor that will not let you drag what you cannot see — unrecoverable.
        /// <see cref="WindowSizing"/> guards startup placement the same way, but it runs during
        /// WindowOpened, before this position is applied, so the check is repeated here.</para>
        /// </summary>
        private void RestorePreviewPosition()
        {
            if (_previewViewer == null) return;
            if (AppOptions.PreviewX is not int savedX || AppOptions.PreviewY is not int savedY) return;

            try
            {
                var screens = _previewViewer.Screens;
                var screen = screens?.ScreenFromPoint(new PixelPoint(savedX, savedY)) ?? screens?.Primary;
                if (screen == null)
                {
                    // No screen information at all - better to leave the window where the platform
                    // put it than to move it somewhere unverifiable.
                    return;
                }

                var area = screen.WorkingArea;
                double scaling = screen.Scaling > 0 ? screen.Scaling : 1.0;
                var frame = _previewViewer.FrameSize ?? _previewViewer.ClientSize;
                int w = (int)Math.Round(frame.Width * scaling);
                int h = (int)Math.Round(frame.Height * scaling);
                if (w <= 0 || h <= 0) return;

                var (x, y) = WindowSizing.FitPosition(savedX, savedY, w, h,
                                                      area.X, area.Y, area.Width, area.Height);
                _previewViewer.Position = new PixelPoint(x, y);
            }
            catch
            {
                // Placement is a convenience; a window that opens in the wrong spot beats one that
                // throws on open.
            }
        }

        /// <summary>Reads the persisted preview window size into <see cref="AppOptions"/>.</summary>
        private void LoadPreviewSizeFromConfig()
        {
            try
            {
                if (_configFilePath == null || !File.Exists(_configFilePath)) return;

                var doc = XDocument.Load(_configFilePath);

                var w = doc.Descendants("PreviewWidth").FirstOrDefault();
                if (w != null && double.TryParse(w.Value.Trim(), NumberStyles.Float,
                        CultureInfo.InvariantCulture, out var width) && width >= 200)
                    AppOptions.PreviewWidth = width;

                var h = doc.Descendants("PreviewHeight").FirstOrDefault();
                if (h != null && double.TryParse(h.Value.Trim(), NumberStyles.Float,
                        CultureInfo.InvariantCulture, out var height) && height >= 150)
                    AppOptions.PreviewHeight = height;

                // Position may legitimately be negative (a monitor left of the primary), so it is
                // range-checked only for being parseable, and validated against real screens on use.
                var x = doc.Descendants("PreviewX").FirstOrDefault();
                if (x != null && int.TryParse(x.Value.Trim(), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out var px))
                    AppOptions.PreviewX = px;

                var y = doc.Descendants("PreviewY").FirstOrDefault();
                if (y != null && int.TryParse(y.Value.Trim(), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out var py))
                    AppOptions.PreviewY = py;
            }
            catch { /* keep the defaults */ }
        }

        /// <summary>Writes the preview window size to the config file.</summary>
        private void SavePreviewSizeToConfig()
        {
            try
            {
                string path = _configFilePath ?? GetWritableConfigPath();
                XDocument doc = File.Exists(path) ? XDocument.Load(path) : new XDocument(new XElement("Settings"));
                var root = doc.Root ?? new XElement("Settings");
                if (doc.Root == null) doc.Add(root);

                void Set(string name, double value)
                {
                    var el = root.Element(name);
                    if (el == null) { el = new XElement(name); root.Add(el); }
                    // Invariant culture: a config written on a comma-decimal locale must still be
                    // readable on a dot-decimal one, and vice versa.
                    el.Value = Math.Round(value).ToString(CultureInfo.InvariantCulture);
                }

                Set("PreviewWidth", AppOptions.PreviewWidth);
                Set("PreviewHeight", AppOptions.PreviewHeight);
                if (AppOptions.PreviewX is int savedX) Set("PreviewX", savedX);
                if (AppOptions.PreviewY is int savedY) Set("PreviewY", savedY);

                Directory.CreateDirectory(Path.GetDirectoryName(path));
                doc.Save(path);
                _configFilePath = path;
            }
            catch { /* best-effort */ }
        }

        #endregion

        /// <summary>
        /// Handles a wildcard-selection request from a panel. Invert applies immediately; Select and
        /// Deselect prompt for a pattern (via <see cref="WildcardSelectDialog"/>) and then apply it to
        /// the panel that raised the request.
        /// </summary>
        private async void OnPanelSelectionActionRequested(object? sender, SelectionAction action)
        {
            if (sender is not TaiDataGrid grid) return;

            if (action == SelectionAction.Invert)
            {
                grid.InvertSelection();
                return;
            }

            bool deselect = action == SelectionAction.DeselectByPattern;
            string title = deselect ? "Deselect by Pattern" : "Select by Pattern";
            string prompt = deselect
                ? "Deselect items whose name matches this pattern (e.g. *.tmp, ~*)."
                : "Select items whose name matches this pattern (e.g. *.jpg, proj*, report?).";

            var dlg = new WildcardSelectDialog(title, prompt);
            if (!await dlg.ShowDialog<bool>(this)) return;

            var matcher = FileSearch.MakeNameMatcher(dlg.Pattern, matchCase: false);
            if (deselect)
                grid.DeselectByPattern(matcher, dlg.FilesOnly);
            else
                grid.SelectByPattern(matcher, dlg.FilesOnly);
        }

        /// <summary>
        /// Opens the scrollable General Help dialog enumerating the app's features and the
        /// keyboard navigation shortcuts.
        /// </summary>
        private void GeneralHelpButton_Click(object? sender, RoutedEventArgs e)
        {
            if (sender is Button b) ToolTip.SetIsOpen(b, false);
            var help = new GeneralHelp();
            help.ShowDialog(this);
        }

        /// <summary>
        /// Opens the Bookmarks dialog. Selecting a bookmark loads it into the Left or Right
        /// panel via the same navigation path a typed-path Enter uses.
        /// </summary>
        private void BookmarksButton_Click(object? sender, RoutedEventArgs e)
        {
            if (sender is Button b) ToolTip.SetIsOpen(b, false);

            var dialog = new BookmarksDialog(
                LPpath.Text ?? string.Empty,
                RPpath.Text ?? string.Empty,
                path => NavigatePanelTo("LP", path),
                path => NavigatePanelTo("RP", path));

            dialog.ShowDialog(this);
        }

        /// <summary>
        /// Right-click "Terminal Here" on a panel: opens a terminal in the folder of the
        /// panel that raised the event (the one under the cursor), no panel activation needed.
        /// </summary>
        private void Handle_TerminalHere(object? sender, EventArgs e)
        {
            string path = ReferenceEquals(sender, RPgrid)
                ? RPpath.Text ?? string.Empty
                : LPpath.Text ?? string.Empty;

            OpenTerminalAt(path);
        }

        /// <summary>
        /// Opens a native terminal at <paramref name="path"/>. Cloud locations have no local
        /// working directory, so those are reported rather than launched.
        /// </summary>
        private void OpenTerminalAt(string path)
        {
            if (CloudPath.IsCloudUri(path))
            {
                new MessageBox("A terminal can't be opened in a cloud or server location.\nSelect a local folder first.",
                    "Terminal").ShowDialog(this);
                return;
            }

            // Honor the user's configured terminal (<Terminal> in Configuration.xml) if set;
            // TerminalLauncher falls back to per-OS auto-detection when it's empty.
            var cfg = SystemInfo.TerminalConfig.Load(_configFilePath);
            string? error = SystemInfo.TerminalLauncher.OpenAt(path, cfg.Command, cfg.Args);
            if (error != null)
                new MessageBox(error, "Terminal").ShowDialog(this);
        }

        /// <summary>
        /// Reads the persisted &lt;Theme&gt; setting (Light/Dark/System, default Light), applies it,
        /// and syncs the picker without triggering a save.
        /// </summary>
        /// <summary>Reads &lt;NaturalSort&gt; (default true) and &lt;SpeedLimit&gt; (bytes a second, default 0 = none).</summary>
        private void LoadTransferAndSortOptions()
        {
            string? path = _configFilePath != null && File.Exists(_configFilePath) ? _configFilePath : null;
            if (path == null) return;
            if (bool.TryParse(ConfigSettings.Load("NaturalSort", path)?.Trim(), out var natural))
                AppOptions.NaturalSort = natural;
            if (long.TryParse(ConfigSettings.Load("SpeedLimit", path)?.Trim(), out var limit) && limit >= 0)
                AppOptions.SpeedLimit = limit;
        }

        /// <summary>Reads the persisted &lt;UseTrash&gt; setting (default true) into <see cref="AppOptions"/>.</summary>
        private void LoadUseTrashFromConfig()
        {
            try
            {
                if (_configFilePath != null && File.Exists(_configFilePath))
                {
                    var el = XDocument.Load(_configFilePath).Descendants("UseTrash").FirstOrDefault();
                    if (el != null && bool.TryParse(el.Value.Trim(), out var v))
                        AppOptions.UseTrash = v;
                }
            }
            catch { /* keep the default (on) */ }
        }

        /// <summary>Reads the persisted &lt;KeepRcloneWarm&gt; setting (default false) into
        /// <see cref="AppOptions"/> and <see cref="RcloneService"/>. Written by the settings dialog.</summary>
        private void LoadKeepRcloneWarmFromConfig()
        {
            try
            {
                if (_configFilePath != null && File.Exists(_configFilePath))
                {
                    var el = XDocument.Load(_configFilePath).Descendants("KeepRcloneWarm").FirstOrDefault();
                    if (el != null && bool.TryParse(el.Value.Trim(), out var v))
                        AppOptions.KeepRcloneWarm = v;
                }
            }
            catch { /* keep the default (off) */ }
            RcloneService.KeepWarm = AppOptions.KeepRcloneWarm;
        }

        /// <summary>Reads the persisted &lt;VerifyCopies&gt; setting (default false) into
        /// <see cref="AppOptions"/>. Written by the settings dialog.</summary>
        private void LoadVerifyCopiesFromConfig()
        {
            try
            {
                if (_configFilePath != null && File.Exists(_configFilePath))
                {
                    var el = XDocument.Load(_configFilePath).Descendants("VerifyCopies").FirstOrDefault();
                    if (el != null && bool.TryParse(el.Value.Trim(), out var v))
                        AppOptions.VerifyCopies = v;
                }
            }
            catch { /* keep the default (off) */ }
        }

        /// <summary>
        /// Reads the persisted &lt;UiScale&gt; setting (0 = auto) into <see cref="AppOptions"/>.
        ///
        /// This does not apply the scale — <see cref="DisplayScaling.Bootstrap"/> already did that in
        /// Main, long before any window existed, because Avalonia locks the scale factor in when the
        /// windowing platform starts. This load exists purely so the settings dialog can show and
        /// round-trip the current value.
        /// </summary>
        private void LoadUiScaleFromConfig()
        {
            try
            {
                if (_configFilePath != null && File.Exists(_configFilePath))
                {
                    var el = XDocument.Load(_configFilePath).Descendants("UiScale").FirstOrDefault();
                    if (el != null && DisplayScaling.TryParseScale(el.Value, out var v) && v >= 0)
                        AppOptions.UiScale = v;
                }
            }
            catch { /* keep the default (auto) */ }
        }

        /// <summary>Reads the persisted per-panel view modes (&lt;LeftViewMode&gt;/&lt;RightViewMode&gt;,
        /// "List" or "Thumbnails"; default List) into <see cref="AppOptions"/>.</summary>
        private void LoadViewModesFromConfig()
        {
            try
            {
                if (_configFilePath != null && File.Exists(_configFilePath))
                {
                    var doc = XDocument.Load(_configFilePath);
                    var left = doc.Descendants("LeftViewMode").FirstOrDefault();
                    if (left != null && Enum.TryParse<GridViewMode>(left.Value.Trim(), true, out var lm))
                        AppOptions.LeftViewMode = lm;
                    var right = doc.Descendants("RightViewMode").FirstOrDefault();
                    if (right != null && Enum.TryParse<GridViewMode>(right.Value.Trim(), true, out var rm))
                        AppOptions.RightViewMode = rm;
                }
            }
            catch { /* keep the defaults (List) */ }
        }

        /// <summary>Writes the current per-panel view modes to the config file.</summary>
        private void SaveViewModesToConfig()
        {
            try
            {
                string path = _configFilePath ?? GetWritableConfigPath();
                XDocument doc = File.Exists(path) ? XDocument.Load(path) : new XDocument(new XElement("Settings"));
                var root = doc.Root ?? new XElement("Settings");
                if (doc.Root == null) doc.Add(root);

                var left = root.Element("LeftViewMode");
                if (left == null) { left = new XElement("LeftViewMode"); root.Add(left); }
                left.Value = AppOptions.LeftViewMode.ToString();

                var right = root.Element("RightViewMode");
                if (right == null) { right = new XElement("RightViewMode"); root.Add(right); }
                right.Value = AppOptions.RightViewMode.ToString();

                Directory.CreateDirectory(Path.GetDirectoryName(path));
                doc.Save(path);
                _configFilePath = path;
            }
            catch { /* best-effort */ }
        }

        /// <summary>Writes the current &lt;UseTrash&gt; option to the config file.</summary>
        private void SaveUseTrashToConfig()
        {
            try
            {
                string path = _configFilePath ?? GetWritableConfigPath();
                XDocument doc = File.Exists(path) ? XDocument.Load(path) : new XDocument(new XElement("Settings"));
                var root = doc.Root ?? new XElement("Settings");
                if (doc.Root == null) doc.Add(root);

                var el = root.Element("UseTrash");
                if (el == null) { el = new XElement("UseTrash"); root.Add(el); }
                el.Value = AppOptions.UseTrash ? "true" : "false";

                Directory.CreateDirectory(Path.GetDirectoryName(path));
                doc.Save(path);
                _configFilePath = path;
            }
            catch { /* best-effort */ }
        }

        private void LoadThemeFromConfig()
        {
            ThemeChoice choice = ThemeChoice.Light;
            try
            {
                if (_configFilePath != null && File.Exists(_configFilePath))
                {
                    var doc = XDocument.Load(_configFilePath);
                    var el = doc.Descendants("Theme").FirstOrDefault();
                    if (el != null && Enum.TryParse<ThemeChoice>(el.Value.Trim(), ignoreCase: true, out var parsed))
                        choice = parsed;
                }
            }
            catch { /* fall back to Light on any parse/IO error */ }

            ThemeManager.Apply(choice);

            // Select the combo item whose Tag matches the choice name (order-independent).
            if (ThemeCombo != null)
            {
                foreach (var obj in ThemeCombo.Items)
                {
                    if (obj is ComboBoxItem item && (item.Tag as string) == choice.ToString())
                    {
                        ThemeCombo.SelectedItem = item;
                        break;
                    }
                }
            }

            _themeUiReady = true;
        }

        /// <summary>Applies and persists the theme when the user picks one from the ComboBox.</summary>
        private void ThemeCombo_SelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (!_themeUiReady) return;                    // ignore the initial programmatic selection
            if (ThemeCombo.SelectedItem is not ComboBoxItem item) return;
            if (!Enum.TryParse<ThemeChoice>(item.Tag as string, out var choice)) return;

            ThemeManager.Apply(choice);
            SaveThemeToConfig(choice);
        }

        /// <summary>
        /// Writes the chosen theme to the &lt;Theme&gt; element of the config file, creating the file
        /// (in the platform's user-config location) if the app didn't load one. Failures are non-fatal.
        /// </summary>
        private void SaveThemeToConfig(ThemeChoice choice)
        {
            try
            {
                string path = _configFilePath ?? GetWritableConfigPath();

                XDocument doc;
                if (File.Exists(path))
                    doc = XDocument.Load(path);
                else
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    doc = new XDocument(new XElement("Settings"));
                }

                var root = doc.Root ?? new XElement("Settings");
                if (doc.Root == null) doc.Add(root);

                var el = root.Element("Theme");
                if (el == null)
                {
                    el = new XElement("Theme");
                    root.Add(el);
                }
                el.Value = choice.ToString();

                doc.Save(path);
                _configFilePath = path;
            }
            catch { /* persistence is best-effort; the in-session choice still applies */ }
        }

        /// <summary>Writes each side's open tab paths and active index to the config file.</summary>
        private void SaveTabsToConfig()
        {
            try
            {
                // Capture live path/state into the active tabs first.
                SaveActiveTabState(true);
                SaveActiveTabState(false);

                string path = _configFilePath ?? GetWritableConfigPath();
                XDocument doc = File.Exists(path) ? XDocument.Load(path) : new XDocument(new XElement("Settings"));
                var root = doc.Root ?? new XElement("Settings");
                if (doc.Root == null) doc.Add(root);

                root.Element("Tabs")?.Remove();
                root.Add(new XElement("Tabs",
                    BuildTabsSide("Left", _lpTabs, _lpActiveTab),
                    BuildTabsSide("Right", _rpTabs, _rpActiveTab)));

                Directory.CreateDirectory(Path.GetDirectoryName(path));
                doc.Save(path);
                _configFilePath = path;
            }
            catch { /* best-effort */ }
        }

        private static XElement BuildTabsSide(string name, List<PanelTab> tabs, int active)
        {
            var el = new XElement(name, new XAttribute("active", active));
            foreach (var t in tabs)
                el.Add(new XElement("Tab", t.Path));
            return el;
        }

        /// <summary>Restores saved tabs (if any) over the seeded single tab on each side.</summary>
        private void LoadTabsFromConfig()
        {
            try
            {
                if (_configFilePath == null || !File.Exists(_configFilePath)) return;
                var tabsEl = XDocument.Load(_configFilePath).Root?.Element("Tabs");
                if (tabsEl == null) return;
                ApplySavedTabs(tabsEl.Element("Left"), isLeft: true);
                ApplySavedTabs(tabsEl.Element("Right"), isLeft: false);
            }
            catch { /* fall back to the seeded single tab */ }
        }

        private void ApplySavedTabs(XElement sideEl, bool isLeft)
        {
            if (sideEl == null) return;

            // Keep only paths that still resolve (cloud/archive are kept as best-effort).
            var paths = sideEl.Elements("Tab").Select(e => e.Value)
                .Where(p => !string.IsNullOrWhiteSpace(p) &&
                            (CloudPath.IsCloudUri(p) || ArchivePath.IsArchiveUri(p) || Directory.Exists(p)))
                .ToList();
            if (paths.Count == 0) return;

            int active = 0;
            int.TryParse(sideEl.Attribute("active")?.Value, out active);
            if (active < 0 || active >= paths.Count) active = 0;

            var tabs = isLeft ? _lpTabs : _rpTabs;
            tabs.Clear();
            foreach (var p in paths)
                tabs.Add(new PanelTab(p) { History = new Stack<string>(), Sort = SortSpec.Default });
            if (isLeft) _lpActiveTab = active; else _rpActiveTab = active;
            LoadTab(isLeft, active);
        }

        /// <summary>
        /// If either panel restored a cloud path, warm the rclone client in the background and, once
        /// it's confirmed ready, re-populate that panel. On a cold start the daemon (plus any OAuth
        /// token refresh) may not be ready when the tab first lists, leaving it stuck at "Loading…";
        /// this re-issues the listing against a ready daemon so the panel loads on its own.
        /// </summary>
        private void WarmRestoredCloudTabs()
        {
            // Servers (sftp://) are left out: their panel waits for rclone itself while logging in.
            bool leftCloud  = CloudPath.IsCloudUri(LPpath.Text ?? "") && !CloudPath.IsServerUri(LPpath.Text ?? "");
            bool rightCloud = CloudPath.IsCloudUri(RPpath.Text ?? "") && !CloudPath.IsServerUri(RPpath.Text ?? "");
            if (!leftCloud && !rightCloud) return;

            Task.Run(async () =>
            {
                try { await RcloneService.GetClientAsync().ConfigureAwait(false); }
                catch { return; } // the panel's own populate surfaces a genuine failure

                Dispatcher.UIThread.Post(() =>
                {
                    bool showHidden = ChkShowHidden?.IsChecked ?? false;
                    if (leftCloud && CloudPath.IsCloudUri(LPpath.Text ?? ""))
                        FileUtility.PopulateFilePanel(LPgrid, LPpath.Text, showHidden, _lpSort);
                    if (rightCloud && CloudPath.IsCloudUri(RPpath.Text ?? ""))
                        FileUtility.PopulateFilePanel(RPgrid, RPpath.Text, showHidden, _rpSort);
                });
            });
        }

        /// <summary>Platform-appropriate, user-writable path for a config file when none was found.</summary>

        /// <summary>The config file this window loaded, or the location one would be created in.
        /// Exposed so the settings dialog edits the same file rather than resolving its own.</summary>
        public string ConfigFilePath => _configFilePath ?? ConfigFile.GetWritablePath();

        /// <summary>The per-platform location the config may always be written to.
        /// Resolution lives in <see cref="ConfigFile"/> so every caller agrees on it.</summary>
        private string GetWritableConfigPath() => ConfigFile.GetWritablePath();

        #region Folder tabs

        private void LPnewTab_Click(object? sender, RoutedEventArgs e) => NewTab(isLeft: true);
        private void RPnewTab_Click(object? sender, RoutedEventArgs e) => NewTab(isLeft: false);

        /// <summary>Handles a keyboard tab shortcut on the panel that raised it.</summary>
        private void OnPanelTabAction(object? sender, TabAction action)
        {
            if (sender is not TaiDataGrid grid) return;
            bool isLeft = ReferenceEquals(grid, LPgrid);
            switch (action)
            {
                case TabAction.New:      NewTab(isLeft); break;
                case TabAction.Close:    CloseTab(isLeft, isLeft ? _lpActiveTab : _rpActiveTab); break;
                case TabAction.Next:     CycleTab(isLeft, +1); break;
                case TabAction.Previous: CycleTab(isLeft, -1); break;
            }
        }

        /// <summary>Moves to the next/previous tab, wrapping around.</summary>
        private void CycleTab(bool isLeft, int direction)
        {
            var tabs = isLeft ? _lpTabs : _rpTabs;
            if (tabs.Count <= 1) return;
            int active = isLeft ? _lpActiveTab : _rpActiveTab;
            int next = (active + direction + tabs.Count) % tabs.Count;
            SwitchTab(isLeft, next);
        }

        /// <summary>Opens a new tab cloning the current folder and switches to it.</summary>
        private void NewTab(bool isLeft)
        {
            SaveActiveTabState(isLeft);
            var tabs = isLeft ? _lpTabs : _rpTabs;
            string current = (isLeft ? LPpath.Text : RPpath.Text) ?? "";
            tabs.Add(new PanelTab(current) { Sort = SortSpec.Default, History = new Stack<string>() });
            int newIndex = tabs.Count - 1;
            if (isLeft) _lpActiveTab = newIndex; else _rpActiveTab = newIndex;
            LoadTab(isLeft, newIndex);
            SaveTabsToConfig();
        }

        /// <summary>Closes a tab (never the last one); if it was active, moves to a neighbor.</summary>
        private void CloseTab(bool isLeft, int index)
        {
            var tabs = isLeft ? _lpTabs : _rpTabs;
            if (tabs.Count <= 1 || index < 0 || index >= tabs.Count) return;

            int active = isLeft ? _lpActiveTab : _rpActiveTab;
            bool closingActive = index == active;
            tabs.RemoveAt(index);

            int newActive = active;
            if (index < active) newActive = active - 1;
            else if (index == active) newActive = Math.Min(active, tabs.Count - 1);
            if (isLeft) _lpActiveTab = newActive; else _rpActiveTab = newActive;

            if (closingActive) LoadTab(isLeft, newActive);   // restore neighbor's state
            else RenderTabBar(isLeft);                       // active tab's live state is unchanged
            SaveTabsToConfig();
        }

        /// <summary>Switches to <paramref name="index"/>, snapshotting the current tab first.</summary>
        private void SwitchTab(bool isLeft, int index)
        {
            var tabs = isLeft ? _lpTabs : _rpTabs;
            int active = isLeft ? _lpActiveTab : _rpActiveTab;
            if (index < 0 || index >= tabs.Count || index == active) return;
            SaveActiveTabState(isLeft);
            if (isLeft) _lpActiveTab = index; else _rpActiveTab = index;
            LoadTab(isLeft, index);
        }

        /// <summary>Snapshots the panel's live state (path/history/sort/filter) into its active tab.</summary>
        private void SaveActiveTabState(bool isLeft)
        {
            if (isLeft)
            {
                if (_lpActiveTab < 0 || _lpActiveTab >= _lpTabs.Count) return;
                var t = _lpTabs[_lpActiveTab];
                t.Path = LPpath.Text ?? "";
                t.History = _lpHistory;                t.Forward = _lpForward;
                t.Sort = _lpSort;
                t.FilterText = LPfilter.Text ?? "";
            }
            else
            {
                if (_rpActiveTab < 0 || _rpActiveTab >= _rpTabs.Count) return;
                var t = _rpTabs[_rpActiveTab];
                t.Path = RPpath.Text ?? "";
                t.History = _rpHistory;                t.Forward = _rpForward;
                t.Sort = _rpSort;
                t.FilterText = RPfilter.Text ?? "";
            }
        }

        /// <summary>Restores a tab's saved state into the panel's live fields and repopulates.</summary>
        private void LoadTab(bool isLeft, int index)
        {
            ClearCompare();   // comparisons are cross-panel and folder-specific
            bool showHidden = ChkShowHidden?.IsChecked ?? false;

            if (isLeft)
            {
                var t = _lpTabs[index];
                _lpHistory = t.History ?? new Stack<string>();                _lpForward = t.Forward ?? new Stack<string>();
                _lpSort = t.Sort;
                LPfilter.Text = t.FilterText;
                LPpath.Text = t.Path;
                LPgrid.SortColumnName = ColumnForSortKey(t.Sort.Key);
                LPgrid.SortAscending = t.Sort.Ascending;
                FileUtility.PopulateFilePanel(LPgrid, t.Path, showHidden, _lpSort);
                RefreshLPGridPostActions();
            }
            else
            {
                var t = _rpTabs[index];
                _rpHistory = t.History ?? new Stack<string>();                _rpForward = t.Forward ?? new Stack<string>();
                _rpSort = t.Sort;
                RPfilter.Text = t.FilterText;
                RPpath.Text = t.Path;
                RPgrid.SortColumnName = ColumnForSortKey(t.Sort.Key);
                RPgrid.SortAscending = t.Sort.Ascending;
                FileUtility.PopulateFilePanel(RPgrid, t.Path, showHidden, _rpSort);
                RefreshRPGridPostActions();
            }
            RenderTabBar(isLeft);
        }

        /// <summary>Keeps the active tab's stored path (and thus its title) in sync after navigation.</summary>
        private void SyncActiveTabTitle(bool isLeft)
        {
            if (isLeft)
            {
                if (_lpActiveTab >= 0 && _lpActiveTab < _lpTabs.Count)
                    _lpTabs[_lpActiveTab].Path = LPpath.Text ?? "";
            }
            else
            {
                if (_rpActiveTab >= 0 && _rpActiveTab < _rpTabs.Count)
                    _rpTabs[_rpActiveTab].Path = RPpath.Text ?? "";
            }
            RenderTabBar(isLeft);
        }

        private IBrush ThemeBrush(string key, IBrush fallback)
            => this.TryFindResource(key, ActualThemeVariant, out var v) && v is IBrush b ? b : fallback;

        /// <summary>Rebuilds a panel's tab strip from its tab list, highlighting the active tab.</summary>
        private void RenderTabBar(bool isLeft)
        {
            var bar = isLeft ? LPtabBar : RPtabBar;
            if (bar == null) return;
            var tabs = isLeft ? _lpTabs : _rpTabs;
            int active = isLeft ? _lpActiveTab : _rpActiveTab;

            bar.Children.Clear();
            var activeBg = ThemeBrush("GridBackgroundBrush", Brushes.White);
            var border = ThemeBrush("BorderSubtleBrush", Brushes.Gray);

            for (int i = 0; i < tabs.Count; i++)
            {
                int idx = i;
                bool isActive = i == active;

                var container = new Border
                {
                    Background = isActive ? activeBg : Brushes.Transparent,
                    BorderBrush = border,
                    BorderThickness = new Thickness(1, 1, 1, 0),
                    CornerRadius = new CornerRadius(3, 3, 0, 0),
                    Height = 22,
                };
                var row = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal };

                var title = new Button
                {
                    Content = tabs[i].Title,
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    FontSize = 11,
                    FontWeight = isActive ? FontWeight.Bold : FontWeight.Normal,
                    Padding = new Thickness(8, 0),
                    Height = 22,
                    VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center,
                };
                title.Click += (_, _) => SwitchTab(isLeft, idx);
                ToolTip.SetTip(title, tabs[i].Path);
                row.Children.Add(title);

                if (tabs.Count > 1)
                {
                    var close = new Button
                    {
                        Content = "×",
                        Background = Brushes.Transparent,
                        BorderThickness = new Thickness(0),
                        FontSize = 12,
                        Padding = new Thickness(2, 0, 5, 0),
                        Height = 22,
                        VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center,
                    };
                    close.Click += (_, _) => CloseTab(isLeft, idx);
                    ToolTip.SetTip(close, "Close tab");
                    row.Children.Add(close);
                }

                // Middle-click anywhere on the tab closes it.
                container.PointerPressed += (s, ev) =>
                {
                    if (ev.GetCurrentPoint(container).Properties.IsMiddleButtonPressed)
                    {
                        CloseTab(isLeft, idx);
                        ev.Handled = true;
                    }
                };

                container.Child = row;
                bar.Children.Add(container);
            }
        }

        #endregion

        /// <summary>
        /// Marks <paramref name="grid"/> as the active panel and updates the active-panel frame
        /// on both grids so exactly one shows the focus border.
        /// </summary>
        private void SetActivePanel(TaiDataGrid grid)
        {
            _activeGrid = grid;
            LPgrid.IsActivePanel = ReferenceEquals(grid, LPgrid);
            RPgrid.IsActivePanel = ReferenceEquals(grid, RPgrid);
        }

        private void LPBackButton_Click(object? sender, RoutedEventArgs e)
        {
            if (_lpHistory.Count > 0)
            {
                _lpForward.Push(LPpath.Text ?? "");   // current becomes a forward step
                LPpath.Text = _lpHistory.Pop();
            }
            else
            {
                // Fallback: navigate up the directory tree
                var parent = ParentOf(LPpath.Text);
                if (!string.IsNullOrEmpty(parent))
                {
                    _lpForward.Push(LPpath.Text ?? "");
                    LPpath.Text = parent;
                }
            }

            LPfilter.Text = "";
            if (ChkShowHidden != null) FileUtility.PopulateFilePanel(LPgrid, LPpath.Text, ChkShowHidden.IsChecked.Value, _lpSort);
            RefreshLPGridPostActions();
        }

        private void RPBackButton_Click(object? sender, RoutedEventArgs e)
        {
            if (_rpHistory.Count > 0)
            {
                _rpForward.Push(RPpath.Text ?? "");
                RPpath.Text = _rpHistory.Pop();
            }
            else
            {
                // Fallback: navigate up the directory tree
                var parent = ParentOf(RPpath.Text);
                if (!string.IsNullOrEmpty(parent))
                {
                    _rpForward.Push(RPpath.Text ?? "");
                    RPpath.Text = parent;
                }
            }

            RPfilter.Text = "";
            if (ChkShowHidden != null) FileUtility.PopulateFilePanel(RPgrid, RPpath.Text, ChkShowHidden.IsChecked.Value, _rpSort);
            RefreshRPGridPostActions();
        }

        private void LPForwardButton_Click(object? sender, RoutedEventArgs e)
        {
            if (_lpForward.Count == 0) return;
            _lpHistory.Push(LPpath.Text ?? "");   // current becomes a back step
            LPpath.Text = _lpForward.Pop();
            LPfilter.Text = "";
            if (ChkShowHidden != null) FileUtility.PopulateFilePanel(LPgrid, LPpath.Text, ChkShowHidden.IsChecked.Value, _lpSort);
            RefreshLPGridPostActions();
        }

        private void RPForwardButton_Click(object? sender, RoutedEventArgs e)
        {
            if (_rpForward.Count == 0) return;
            _rpHistory.Push(RPpath.Text ?? "");
            RPpath.Text = _rpForward.Pop();
            RPfilter.Text = "";
            if (ChkShowHidden != null) FileUtility.PopulateFilePanel(RPgrid, RPpath.Text, ChkShowHidden.IsChecked.Value, _rpSort);
            RefreshRPGridPostActions();
        }

        private void RPgrid_GridItemDoubleClick(object? sender, GridHoverItem e)
        {
            var it = e.ItemUnderMouse as AFileEntry;

            // Kill the tooltip if any
            if (sender != null)
                ToolTip.SetIsOpen((TaiDataGrid)sender,false);

            // Double-clicking an archive file enters it like a folder.
            if (TryEnterArchive(RPgrid, RPpath, _rpHistory, it)) return;

            // Images go to the integrated viewer when it is enabled, on every platform.
            if (TryOpenIntegratedImageViewer(RPpath.Text, it)) return;

            if (it == null) return;

            if (it.Typ)
            {
                PushHistory(false, RPpath.Text);
                RPpath.Text = JoinChildPath(RPpath.Text, it.Name);
                if (ChkShowHidden != null)
                    FileUtility.PopulateFilePanel(RPgrid, RPpath.Text, ChkShowHidden.IsChecked.Value, _rpSort);

                RPfilter.Text = "";
                RefreshRPGridPostActions();
                return;
            }

            // Every other file goes to whatever the OS has registered for it, on every platform.
            OpenWithOperatingSystem(RPpath.Text, it);
        }

        private void LPgrid_GridItemDoubleClick(object? sender, GridHoverItem e)
        {
            var it = e.ItemUnderMouse as AFileEntry;

            // Kill the tooltip if any
            if (sender != null)
                ToolTip.SetIsOpen((TaiDataGrid)sender,false);

            // Double-clicking an archive file enters it like a folder.
            if (TryEnterArchive(LPgrid, LPpath, _lpHistory, it)) return;

            // Images go to the integrated viewer when it is enabled, on every platform.
            if (TryOpenIntegratedImageViewer(LPpath.Text, it)) return;

            if (it == null) return;

            if (it.Typ)
            {
                PushHistory(true, LPpath.Text);
                LPpath.Text = JoinChildPath(LPpath.Text, it.Name);
                if (ChkShowHidden != null)
                    FileUtility.PopulateFilePanel(LPgrid, LPpath.Text, ChkShowHidden.IsChecked.Value, _lpSort);

                LPfilter.Text = "";
                RefreshLPGridPostActions();
                return;
            }

            // Every other file goes to whatever the OS has registered for it, on every platform.
            OpenWithOperatingSystem(LPpath.Text, it);
        }

        /// <summary>
        /// Hands a file to the operating system to open with whatever handler it has registered —
        /// the shell on Windows, Launch Services on macOS, the desktop's MIME associations on Linux.
        /// An executable runs, an image opens in the image viewer, a track plays.
        ///
        /// <para>Deliberately not gated on a list of known extensions. Deciding what can open a file
        /// is the operating system's job and it already knows; an allowlist here could only ever be
        /// an out-of-date subset of what the machine can actually handle.</para>
        ///
        /// <para>On Linux this uses xdg-open even for files carrying an execute bit, so a
        /// double-click never runs a binary that the desktop would rather open in an editor.
        /// Windows and macOS put SmartScreen and Gatekeeper in front of launching; Linux has no
        /// equivalent, so the safer reading of "open" is the one that does not execute.</para>
        /// </summary>
        private void OpenWithOperatingSystem(string panelPath, AFileEntry? entry)
        {
            if (entry == null || entry.Typ || string.IsNullOrEmpty(panelPath)) return;

            string fullPath = JoinChildPath(panelPath, entry.Name);
            string localPath = fullPath;

            // The OS can only open a real file, so anything the local provider does not own has to
            // become one first.
            if (ProviderRegistry.For(fullPath).IsRemote)
            {
                new MessageBox(
                    $"\"{entry.Name}\" is on a cloud remote.\n\n" +
                    "Copy it to a local folder first, then open it from there.",
                    "Cannot open remote file").ShowDialog(this);
                return;
            }

            if (ArchivePath.IsArchiveUri(fullPath))
            {
                string? temp = ExtractArchiveEntryToTemp(panelPath, entry.Name);
                if (string.IsNullOrEmpty(temp))
                {
                    new MessageBox($"Could not extract \"{entry.Name}\" from the archive.",
                                   "Cannot open file").ShowDialog(this);
                    return;
                }
                localPath = temp;
            }

            try
            {
                if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                {
                    // UseShellExecute is what makes this the shell's decision rather than ours.
                    Process.Start(new ProcessStartInfo { FileName = localPath, UseShellExecute = true });
                }
                else
                {
                    WatchLauncher(OpenFileWithDefaultApp(localPath), entry.Name);
                }
            }
            catch (Exception ex)
            {
                // No registered handler, or no xdg-open on the box. Previously this threw straight
                // out of the double-click handler.
                new MessageBox(
                    $"Could not open \"{entry.Name}\" with the system default application.\n\n{ex.Message}",
                    "Cannot open file").ShowDialog(this);
            }
        }

        /// <summary>Launches the platform's opener and returns the launcher process.</summary>
        private Process? OpenFileWithDefaultApp(string filePath)
        {
            string launcher = RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? "open" : "xdg-open";

            return Process.Start(new ProcessStartInfo
            {
                FileName = launcher,
                Arguments = "\"" + filePath + "\"",
                UseShellExecute = false,
            });
        }

        /// <summary>
        /// Reports a launcher that failed to open the file.
        ///
        /// <para><c>xdg-open</c> and <c>open</c> signal "no handler for this type" with an exit
        /// code, not an exception — so without this the launch appears to succeed and simply
        /// nothing happens, which is the least helpful outcome available.</para>
        ///
        /// <para>Only a quick failure is reported. Some xdg-open configurations exec the handler in
        /// place, so the process can stay alive for as long as the viewer is open; a non-zero exit
        /// minutes later means the user closed that application, not that the file failed to open.</para>
        /// </summary>
        private void WatchLauncher(Process? launcher, string fileName)
        {
            if (launcher == null) return;

            var started = DateTime.UtcNow;
            launcher.EnableRaisingEvents = true;
            launcher.Exited += (_, _) =>
            {
                int code;
                try { code = launcher.ExitCode; } catch { return; }

                if (code == 0 || DateTime.UtcNow - started > TimeSpan.FromSeconds(2)) return;

                Dispatcher.UIThread.Post(() =>
                    new MessageBox(
                        $"Nothing on this system is registered to open \"{fileName}\".\n\n" +
                        "Set a default application for this file type in your desktop settings.",
                        "No handler for this file").ShowDialog(this));
            };
        }

        private bool FileExtensionIsImage(string v)
        {
            bool result = false;

            foreach (string s in ImageStuff)
            {
                if (v.ToUpper().EndsWith(s))
                {
                    result = true;
                    break;
                }
            }

            return result;
        }

        private void MainWindowGridContainer_SizeChanged(object? sender, SizeChangedEventArgs e)
        {

            // Must match the middle ColumnDefinition's MaxWidth in MainWindow.axaml; otherwise the
            // grids are sized wrong and the right panel spills past the window edge.
            double centerWidth = 178;
            double nwidth = (e.NewSize.Width - centerWidth - 24) / 2;

            double nheight = ((e.NewSize.Height) - 30 - 26 - 24) * .7;

            // Row 2 (the 0.7* row) must also make room for the per-panel tab bar (26px), the
            // wrapping StackPanel's 8px vertical margin, and the grid control's own 12px horizontal
            // scrollbar — otherwise the grid renders taller than its row and spills over the button
            // panel below. Subtract for those here so the grid fits within its row.
            _lastPanelSize = (nwidth, nheight);
            LPgrid.SetGridSize((int)(nwidth - 8 - TreeWidth(LPtree)), (int)nheight - 58);
            RPgrid.SetGridSize((int)(nwidth - 8 - TreeWidth(RPtree)), (int)nheight - 58);
            LPtree.Height = RPtree.Height = Math.Max(40, nheight - 58 + 12);

            // here we should also set the sizes for other elements of the UI
            // like the center buttons between the file grids


        }

        private void RefreshLPGrid ()
        {
            if (LPpath.Text != null)
                if (ChkShowHidden != null)
                    FileUtility.PopulateFilePanel(LPgrid, LPpath.Text, ChkShowHidden.IsChecked.Value, _lpSort);
            CaptureUnfilteredItems(LPgrid, ref _lpUnfilteredItems);
            ApplyFilter(LPgrid, LPfilter.Text, _lpUnfilteredItems);
            UpdateStatusBar();
        }

        private void RefreshRPGrid()
        {
            if (RPpath.Text != null)
                if (ChkShowHidden != null)
                    FileUtility.PopulateFilePanel(RPgrid, RPpath.Text, ChkShowHidden.IsChecked.Value, _rpSort);
            CaptureUnfilteredItems(RPgrid, ref _rpUnfilteredItems);
            ApplyFilter(RPgrid, RPfilter.Text, _rpUnfilteredItems);
            UpdateStatusBar();
        }

        #region Breadcrumb Path Bar

        private void UpdateBreadcrumbs(string path, ItemsControl breadcrumbs, string side)
        {
            if (string.IsNullOrEmpty(path)) return;

            if (CloudPath.IsCloudUri(path))
            {
                UpdateCloudBreadcrumbs(path, breadcrumbs, side);
                return;
            }

            if (ArchivePath.IsArchiveUri(path) && NestedArchives.OuterOf(ArchivePath.Parse(path).ArchiveFsPath) != null)
            {
                UpdateNestedArchiveBreadcrumbs(path, breadcrumbs, side);
                return;
            }

            var items = new List<Control>();

            var separator = Path.DirectorySeparatorChar;
            var segments = path.Split(separator, StringSplitOptions.RemoveEmptyEntries);

            // Add root segment
            var isWindows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

            // Handle root-only path (e.g., "/" on Linux or "C:\" on Windows)
            if (segments.Length == 0)
            {
                var rootOnlyButton = CreateBreadcrumbButton("/", separator.ToString(), side);
                items.Add(rootOnlyButton);
                breadcrumbs.ItemsSource = items;
                return;
            }

            var rootPath = isWindows
                ? segments[0] + separator
                : separator.ToString();

            var rootButton = CreateBreadcrumbButton(
                isWindows ? segments[0] : "/",
                rootPath, side);
            items.Add(rootButton);

            // Build cumulative path for each segment
            var cumulativePath = rootPath;
            var startIndex = isWindows ? 1 : 0;

            for (int i = startIndex; i < segments.Length; i++)
            {
                // Add separator label
                var sepLabel = new TextBlock
                {
                    Text = " \u203a ",
                    VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                    Foreground = new SolidColorBrush(Colors.Gray),
                    FontSize = 13
                };
                items.Add(sepLabel);

                // Build cumulative path
                cumulativePath = cumulativePath.TrimEnd(separator) + separator + segments[i];

                var segButton = CreateBreadcrumbButton(segments[i], cumulativePath, side);
                items.Add(segButton);
            }

            breadcrumbs.ItemsSource = items;
        }

        /// <summary>
        /// Inside an archive opened from another archive: the first crumb is the outer archive's
        /// folder (where Up goes from the root), named by the chain of archives, then the inner
        /// archive's folders. The temporary copy's own location is never shown.
        /// </summary>
        private void UpdateNestedArchiveBreadcrumbs(string path, ItemsControl breadcrumbs, string side)
        {
            var ap = ArchivePath.Parse(path);
            string outerEntry = NestedArchives.OuterOf(ap.ArchiveFsPath)!;
            var items = new List<Control>();
            string chain = NestedArchives.Describe(ArchivePath.RootUriFor(ap.ArchiveFsPath));
            // "archive:///home/me/a.zip!/sub/inner.zip!/" → "a.zip › sub › inner.zip"
            string label = string.Join(" \u203a ", chain.Substring(ArchivePath.Scheme.Length)
                .Split(new[] { ArchivePath.Marker }, StringSplitOptions.RemoveEmptyEntries)
                .Select((part, i) => i == 0 ? Path.GetFileName(part) : part.Replace("/", " \u203a ")));
            items.Add(CreateBreadcrumbButton("\U0001F4E6 " + label, ArchivePath.Parse(outerEntry).ParentUri(), side));
            var cumulative = new ArchivePath(ap.ArchiveFsPath, "");
            items.Add(CreateBreadcrumbButton("/", cumulative.FullUri, side));
            foreach (var seg in ap.EntryPath.Split('/', StringSplitOptions.RemoveEmptyEntries))
            {
                items.Add(new TextBlock
                {
                    Text = " \u203a ",
                    VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                    Foreground = new SolidColorBrush(Colors.Gray),
                    FontSize = 13,
                });
                cumulative = cumulative.Join(seg);
                items.Add(CreateBreadcrumbButton(seg, cumulative.FullUri, side));
            }
            breadcrumbs.ItemsSource = items;
        }

        private void UpdateCloudBreadcrumbs(string path, ItemsControl breadcrumbs, string side)
        {
            var items = new List<Control>();
            var cp = CloudPath.Parse(path);

            var rootPath = cp.WithPath("").FullUri;
            items.Add(CreateBreadcrumbButton($"{cp.UriScheme}{cp.Remote}", rootPath, side));

            if (string.IsNullOrEmpty(cp.Path))
            {
                breadcrumbs.ItemsSource = items;
                return;
            }

            var segments = cp.Path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            var cumulative = "";
            foreach (var seg in segments)
            {
                items.Add(new TextBlock
                {
                    Text = " \u203a ",
                    VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                    Foreground = new SolidColorBrush(Colors.Gray),
                    FontSize = 13,
                });

                cumulative = string.IsNullOrEmpty(cumulative) ? seg : $"{cumulative}/{seg}";
                var fullUri = cp.WithPath(cumulative).FullUri;
                items.Add(CreateBreadcrumbButton(seg, fullUri, side));
            }

            breadcrumbs.ItemsSource = items;
        }

        private Button CreateBreadcrumbButton(string label, string fullPath, string side)
        {
            var btn = new Button
            {
                Content = label,
                Tag = new string[] { fullPath, side },
                Padding = new Avalonia.Thickness(4, 1),
                Margin = new Avalonia.Thickness(0),
                MinWidth = 0,
                MinHeight = 0,
                FontSize = 12,
                Background = Brushes.Transparent,
                BorderThickness = new Avalonia.Thickness(0),
                Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            };
            btn.Click += BreadcrumbSegment_Click;
            return btn;
        }

        private void BreadcrumbSegment_Click(object? sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not string[] info) return;

            var targetPath = info[0];
            var side = info[1];

            if (side == "LP")
            {
                if (!string.IsNullOrEmpty(LPpath.Text))
                    PushHistory(true, LPpath.Text);
                LPpath.Text = targetPath;
                LPfilter.Text = "";
                if (ChkShowHidden != null)
                    FileUtility.PopulateFilePanel(LPgrid, LPpath.Text, ChkShowHidden.IsChecked.Value, _lpSort);
                RefreshLPGridPostActions();
            }
            else
            {
                if (!string.IsNullOrEmpty(RPpath.Text))
                    PushHistory(false, RPpath.Text);
                RPpath.Text = targetPath;
                RPfilter.Text = "";
                if (ChkShowHidden != null)
                    FileUtility.PopulateFilePanel(RPgrid, RPpath.Text, ChkShowHidden.IsChecked.Value, _rpSort);
                RefreshRPGridPostActions();
            }
        }

        private void EnterPathEditMode(string side)
        {
            if (side == "LP")
            {
                _lpPathBeforeEdit = LPpath.Text ?? "";
                LPbreadcrumbBorder.IsVisible = false;
                LPpath.IsVisible = true;
                LPpath.Focus();
                LPpath.SelectAll();
            }
            else
            {
                _rpPathBeforeEdit = RPpath.Text ?? "";
                RPbreadcrumbBorder.IsVisible = false;
                RPpath.IsVisible = true;
                RPpath.Focus();
                RPpath.SelectAll();
            }
        }

        private void ExitPathEditMode(string side)
        {
            if (side == "LP")
            {
                LPpath.IsVisible = false;
                LPbreadcrumbBorder.IsVisible = true;
                UpdateBreadcrumbs(LPpath.Text, LPbreadcrumbs, "LP");
            }
            else
            {
                RPpath.IsVisible = false;
                RPbreadcrumbBorder.IsVisible = true;
                UpdateBreadcrumbs(RPpath.Text, RPbreadcrumbs, "RP");
            }
        }

        #endregion

        /// <summary>
        /// Shows a flyout listing the Linux servers from Configuration.xml (sftp://) and the configured rclone
        /// cloud remotes (cloud://); selecting one navigates the given panel there, so nobody has to type the
        /// URI by hand. "Linux servers…" opens the dialog that adds and edits servers.
        /// </summary>
        private async Task ShowCloudRemotesAsync(Button anchor, string side)
        {
            var items = new List<object>();

            // The Linux servers kept in Configuration.xml come first: they need no rclone remote, and a
            // server whose password is {ASK} asks for it when the panel opens it.
            ServerStore.Reload();
            foreach (var server in ServerStore.All)
            {
                var s = server; // capture per-iteration for the closure
                var mi = new MenuItem { Header = $"{CloudPath.ServerScheme}{s.Name}/    ({s.Display})" };
                mi.Click += (_, _) => NavigatePanelTo(side, s.StartUri);
                items.Add(mi);
            }
            var manage = new MenuItem { Header = ServerStore.All.Count == 0 ? "Add a Linux server…" : "Linux servers…" };
            manage.Click += (_, _) => ShowServersDialog();
            items.Add(manage);
            if (ServerStore.All.Any(s => ServerSessions.HasPassword(s.Name)))
            {
                var forget = new MenuItem { Header = "Forget server passwords" };
                forget.Click += (_, _) => ServerSessions.ForgetAll();
                items.Add(forget);
            }
            var connect = new MenuItem { Header = "Connect to Server (SFTP, SMB, FTP, WebDAV)…" };
            connect.Click += (_, _) => OpenConnectServer(side == "LP");
            items.Add(connect);
            items.Add(new Separator());

            var remotes = new List<string>();
            if (!RcloneService.IsInstalled())
            {
                items.Add(new MenuItem { Header = "Cloud remotes: rclone isn't installed (see %RCLONEDIAG%)", IsEnabled = false });
            }
            else
            {
                try
                {
                    remotes = await RcloneRemoteManager.ListRemotesAsync();
                }
                catch (Exception ex)
                {
                    items.Add(new MenuItem { Header = $"Could not list cloud remotes: {ex.Message}", IsEnabled = false });
                }

                if (remotes.Count == 0)
                    items.Add(new MenuItem { Header = "No cloud remotes yet: the %RCLONECONFIG% button adds one", IsEnabled = false });
                foreach (var name in remotes)
                {
                    var remote = name; // capture per-iteration for the closure
                    var mi = new MenuItem { Header = $"{CloudPath.Scheme}{remote}/" };
                    mi.Click += (_, _) => NavigatePanelToCloud(side, remote);
                    items.Add(mi);
                }
                items.AddRange(await MountMenuItemsAsync(side, remotes));
            }

            var flyout = new MenuFlyout { ItemsSource = items };
            flyout.ShowAt(anchor);
        }

        /// <summary>Opens the Linux Servers dialog; its "Open in … panel" buttons navigate a panel.</summary>
        private void ShowServersDialog()
        {
            var dialog = new ServersDialog((side, uri) => NavigatePanelTo(side, uri));
            dialog.ShowDialog(this);
        }

        /// <summary>Opens a non-modal recursive search window rooted at the given panel's current folder.</summary>
        private void OpenSearch(string side)
        {
            string root = (side == "LP" ? LPpath.Text : RPpath.Text) ?? "";
            if (string.IsNullOrEmpty(root)) return;

            var win = new SearchWindow(root, hit => NavigateToHit(side, hit));
            win.Show(this);
        }

        /// <summary>
        /// Shows a search hit in the originating panel: opens a folder hit, or opens a file's folder
        /// with the cursor on (and selecting) the file.
        /// </summary>
        private void NavigateToHit(string side, SearchHit hit)
        {
            if (hit.IsDir)
            {
                NavigatePanelTo(side, hit.FullPath);
                return;
            }
            PutCursorOnNextListing(side == "LP", hit.Folder, hit.Name, isDir: false);
            NavigatePanelTo(side, hit.Folder);
        }

        /// <summary>Navigates a panel to the root of a cloud remote, mirroring a typed-path Enter.</summary>
        private void NavigatePanelToCloud(string side, string remote)
            => NavigatePanelTo(side, $"{CloudPath.Scheme}{remote}/");

        /// <summary>
        /// Navigates a panel to the given path exactly like a typed-path Enter: pushes the current
        /// path onto the back-history, clears the filter, populates the grid, and switches to the
        /// breadcrumb display. Works for local paths and cloud:// URIs alike.
        /// </summary>
        private void NavigatePanelTo(string side, string path)
        {
            bool showHidden = ChkShowHidden?.IsChecked ?? false;

            if (side == "LP")
            {
                if (!string.IsNullOrEmpty(LPpath.Text)) PushHistory(true, LPpath.Text);
                LPpath.Text = path;
                LPfilter.Text = "";
                FileUtility.PopulateFilePanel(LPgrid, path, showHidden, _lpSort);
                RefreshLPGridPostActions();
                ExitPathEditMode("LP");
            }
            else
            {
                if (!string.IsNullOrEmpty(RPpath.Text)) PushHistory(false, RPpath.Text);
                RPpath.Text = path;
                RPfilter.Text = "";
                FileUtility.PopulateFilePanel(RPgrid, path, showHidden, _rpSort);
                RefreshRPGridPostActions();
                ExitPathEditMode("RP");
            }
        }

        /// <summary>
        /// Shows a flyout of the machine's ready drives / mounted volumes; selecting one navigates
        /// the given panel to that drive's root (a Windows drive letter, or a Unix mount point).
        /// </summary>
        private void ShowDrives(Button anchor, string side)
        {
            var items = new List<object>();
            var devices = Devices.List();
            foreach (var d in devices)
            {
                string root = d.Root;
                string label = root + (string.IsNullOrEmpty(d.Label) || d.Label == root ? "" : $"   ({d.Label})") +
                               (d.Total > 0 ? $"   · {ProgressFormat.Bytes(d.Free)} free" : "");
                var mi = new MenuItem { Header = label };
                mi.Click += (_, _) => NavigatePanelTo(side, root);
                items.Add(mi);
            }
            var ejectable = devices.Where(d => d.CanEject).ToList();
            if (items.Count > 0) items.Add(new Separator());
            foreach (var d in ejectable)
            {
                var device = d;
                var eject = new MenuItem { Header = $"⏏ Eject {device.Display}" };
                eject.Click += async (_, _) =>
                {
                    string? problem = await EjectDeviceAsync(device);
                    await new MessageBox(problem == null ? $"{device.Display} was ejected. It's safe to take out." : $"{device.Display} wasn't ejected: {problem}",
                                         "Eject").ShowDialog(this);
                };
                items.Add(eject);
            }
            var all = new MenuItem { Header = "Drives and Devices…" };
            all.Click += (_, _) => OpenDevices();
            items.Add(all);

            var flyout = new MenuFlyout { ItemsSource = items };
            flyout.ShowAt(anchor);
        }

        private void RefreshLPGridPostActions()
        {
            CaptureUnfilteredItems(LPgrid, ref _lpUnfilteredItems);
            ApplyFilter(LPgrid, LPfilter.Text, _lpUnfilteredItems);
            UpdateStatusBar();
            UpdateBreadcrumbs(LPpath.Text, LPbreadcrumbs, "LP");
            AfterPanelNavigated(isLeft: true);
            UpdateAccessibleNames();
        }

        private void RefreshRPGridPostActions()
        {
            CaptureUnfilteredItems(RPgrid, ref _rpUnfilteredItems);
            ApplyFilter(RPgrid, RPfilter.Text, _rpUnfilteredItems);
            UpdateStatusBar();
            UpdateBreadcrumbs(RPpath.Text, RPbreadcrumbs, "RP");
            AfterPanelNavigated(isLeft: false);
            UpdateAccessibleNames();
        }

        // In-flight thumbnail generation per panel; cancelled when the panel re-lists or navigates away.
        private CancellationTokenSource? _lpThumbCts;
        private CancellationTokenSource? _rpThumbCts;

        /// <summary>
        /// Kicks off (or restarts) background thumbnail generation for a panel's currently shown
        /// images. No-op unless the panel is in Thumbnails view and the folder is local (cloud and
        /// archive folders are skipped — a recursive download/extract per image would be far too slow).
        /// Already-generated rows are left alone; each new thumbnail fills its tile as it completes.
        /// </summary>
        private void RequestThumbnails(TaiDataGrid grid)
        {
            bool isLeft = ReferenceEquals(grid, LPgrid);

            // Cancel any run still in flight for this panel before starting a new one.
            var oldCts = isLeft ? _lpThumbCts : _rpThumbCts;
            oldCts?.Cancel();
            oldCts?.Dispose();
            var cts = new CancellationTokenSource();
            if (isLeft) _lpThumbCts = cts; else _rpThumbCts = cts;

            if (grid.ViewMode != GridViewMode.Thumbnails) return;

            string path = isLeft ? LPpath.Text : RPpath.Text;
            if (string.IsNullOrEmpty(path)) return;

            var provider = ProviderRegistry.For(path);
            if (provider.IsRemote) return;                                             // cloud: skip
            if (provider is DirOpusReImagined.FileSystem.Archive.ArchiveFileProvider) return;  // archive: skip

            // Include Pending as well as None: a previous pass cancelled mid-flight (we just cancelled its
            // CTS above) can leave items stuck in Pending with no thumbnail, so this pass must retry them.
            // Loaded/Failed are terminal and skipped.
            var targets = grid.Items.OfType<AFileEntry>()
                .Where(e => !e.Typ && ThumbnailCache.CanThumbnail(e.Name, provider) &&
                            (e.ThumbState == ThumbnailState.None || e.ThumbState == ThumbnailState.Pending))
                .ToList();
            if (targets.Count == 0) return;

            _ = GenerateThumbnailsAsync(grid, provider, path, targets, cts.Token);
        }

        /// <summary>Generates thumbnails for <paramref name="targets"/> with bounded concurrency,
        /// filling each row's tile and repainting as results land. All failures degrade to a generic
        /// icon (ThumbState = Failed).</summary>
        private async Task GenerateThumbnailsAsync(
            TaiDataGrid grid, DirOpusReImagined.FileSystem.IFileProvider provider,
            string path, List<AFileEntry> targets, CancellationToken ct)
        {
            using var sem = new SemaphoreSlim(4);
            var tasks = new List<Task>();

            foreach (var entry in targets)
            {
                tasks.Add(Task.Run(async () =>
                {
                    await sem.WaitAsync(ct);
                    try
                    {
                        if (ct.IsCancellationRequested) return;
                        entry.ThumbState = ThumbnailState.Pending;

                        string full = FileUtility.JoinPanelPath(path, entry.Name);
                        var stat = provider.Stat(full);
                        long size = stat?.Size ?? 0;
                        long mt = stat?.LastModified.Ticks ?? 0;

                        var bmp = await ThumbnailCache.GetOrCreateAsync(
                            provider, full, entry.Name, grid.ThumbnailSize, size, mt, ct);

                        if (ct.IsCancellationRequested) return;

                        entry.Thumbnail = bmp;
                        entry.ThumbState = bmp != null ? ThumbnailState.Loaded : ThumbnailState.Failed;

                        Dispatcher.UIThread.Post(() =>
                        {
                            if (!ct.IsCancellationRequested && grid.ViewMode == GridViewMode.Thumbnails)
                                grid.ReRender();
                        });
                    }
                    catch (OperationCanceledException) { }
                    catch { entry.ThumbState = ThumbnailState.Failed; }
                    finally { sem.Release(); }
                }, ct));
            }

            try { await Task.WhenAll(tasks); } catch { /* cancellations/failures already handled per-item */ }
        }

        // ---- Per-panel List / Thumbnails view toggle ----

        private void LPviewToggle_Click(object? sender, RoutedEventArgs e) => ToggleViewMode(LPgrid, isLeft: true);
        private void RPviewToggle_Click(object? sender, RoutedEventArgs e) => ToggleViewMode(RPgrid, isLeft: false);

        private void ToggleViewMode(TaiDataGrid grid, bool isLeft)
        {
            var next = grid.ViewMode == GridViewMode.List ? GridViewMode.Thumbnails : GridViewMode.List;
            ApplyViewMode(grid, isLeft, next);
        }

        /// <summary>Applies a view mode to a panel: sets the grid, remembers it (persisted on close),
        /// updates the toggle glyph, and kicks off thumbnail generation if switching to Thumbnails.</summary>
        private void ApplyViewMode(TaiDataGrid grid, bool isLeft, GridViewMode mode)
        {
            grid.ViewMode = mode;   // no-op + no redraw if unchanged
            if (isLeft) AppOptions.LeftViewMode = mode; else AppOptions.RightViewMode = mode;
            UpdateViewToggleGlyph(isLeft ? LPviewToggle : RPviewToggle, mode);
            RequestThumbnails(grid);
        }

        /// <summary>The toggle shows the icon of the view you'd switch TO.</summary>
        private void UpdateViewToggleGlyph(Button btn, GridViewMode mode)
        {
            btn.Content = mode == GridViewMode.List ? "▦" : "☰";
        }

        /// <summary>
        /// Fires when a panel has finished (re)populating — including the asynchronous completion of
        /// a remote/cloud listing. Captures the *real* item list as the unfiltered baseline and
        /// re-applies the active filter, so the snapshot is never the transient "Loading…" row that
        /// a synchronous post-action would otherwise grab from an async populate.
        /// </summary>
        private void OnPanelPopulated(TaiDataGrid grid)
        {
            // A fresh listing invalidates any active comparison (rows are rebuilt unmarked).
            _comparing = false;

            // Labels first, so the filter can match tag:name.
            string? shown = ReferenceEquals(grid, LPgrid) ? LPpath.Text : RPpath.Text;
            ApplyLabels(grid, shown);
            ApplyFolderSizes(grid, shown);
            RequestGitStatus(grid, shown);

            if (ReferenceEquals(grid, LPgrid))
            {
                LPgrid.SourcePath = LPpath.Text ?? "";
                CaptureUnfilteredItems(LPgrid, ref _lpUnfilteredItems);
                ApplyFilter(LPgrid, LPfilter.Text, _lpUnfilteredItems);
                SyncActiveTabTitle(isLeft: true);
            }
            else if (ReferenceEquals(grid, RPgrid))
            {
                RPgrid.SourcePath = RPpath.Text ?? "";
                CaptureUnfilteredItems(RPgrid, ref _rpUnfilteredItems);
                ApplyFilter(RPgrid, RPfilter.Text, _rpUnfilteredItems);
                SyncActiveTabTitle(isLeft: false);
            }
            AfterPanelPopulated(grid);
            UpdateFlatToggle(grid);
            UpdateStatusBar();
        }

        /// <summary>
        /// Handles a drag-and-drop from one panel onto the other (or onto a folder row): reuses the
        /// same transfer pipeline as the Copy/Move buttons. Copy by default; Move when Shift is held.
        /// The destination is resolved from the drop panel's own path box (the authoritative current
        /// folder) so it never lands on an empty/root path.
        /// </summary>
        private async void OnPanelFilesDropped(object? sender, FilesDroppedEventArgs e)
        {
            if (e.Entries == null || e.Entries.Count == 0) return;

            // Destination base = the current path of whichever panel received the drop.
            string destBase = ReferenceEquals(sender, LPgrid) ? (LPpath.Text ?? "")
                            : ReferenceEquals(sender, RPgrid) ? (RPpath.Text ?? "")
                            : "";
            string source = e.SourcePath ?? "";
            if (string.IsNullOrEmpty(destBase) || string.IsNullOrEmpty(source)) return;

            // Drop onto a folder row → into that subfolder; otherwise the panel's current directory.
            string target = string.IsNullOrEmpty(e.TargetSubfolder) ? destBase : JoinChildPath(destBase, e.TargetSubfolder);

            // No-op: items already live in the destination folder.
            if (string.Equals(target, source, StringComparison.OrdinalIgnoreCase)) return;

            // Refuse to drop a folder into itself or its own subtree (would recurse forever).
            foreach (var entry in e.Entries)
            {
                if (!entry.Typ) continue;
                string entryPath = JoinChildPath(source, entry.Name);
                if (string.Equals(target, entryPath, StringComparison.OrdinalIgnoreCase) ||
                    target.StartsWith(entryPath + "/", StringComparison.OrdinalIgnoreCase) ||
                    target.StartsWith(entryPath + "\\", StringComparison.OrdinalIgnoreCase))
                    return;
            }

            var selected = new List<object>(e.Entries);
            await RunPanelTransferAsync(selected, source, target, e.Move);
        }

        private void CaptureUnfilteredItems(TaiDataGrid grid, ref List<object> store)
        {
            store = new List<object>(grid.Items);
        }

        private void ApplyFilter(TaiDataGrid grid, string filterText, List<object> unfilteredItems)
        {
            if (string.IsNullOrWhiteSpace(filterText))
            {
                if (grid.Items.Count != unfilteredItems.Count)
                {
                    grid.Items = new List<object>(unfilteredItems);
                    grid.SuspendRendering = false;
                }
                RequestThumbnails(grid);
                return;
            }

            // Wildcard match (e.g. *.jpg) when the text contains * or ?, otherwise substring (e.g. jpg);
            // several patterns separated by ";" match if any does (e.g. *.cs;*.axaml).
            // tag:name matches a colour label or tag.
            var matches = SavedFilters.EntryMatcher(filterText);
            var filtered = unfilteredItems.Where(item =>
            {
                if (item is AFileEntry af)
                    return matches(af.Name, af.Label.Has);
                return true;
            }).ToList();

            grid.SuspendRendering = true;
            grid.Items = filtered;
            grid.SuspendRendering = false;
            RequestThumbnails(grid);
        }

        private void LPfilter_KeyUp(object? sender, KeyEventArgs e)
        {
            ApplyFilter(LPgrid, LPfilter.Text, _lpUnfilteredItems);
            UpdateStatusBar();
        }

        private void RPfilter_KeyUp(object? sender, KeyEventArgs e)
        {
            ApplyFilter(RPgrid, RPfilter.Text, _rpUnfilteredItems);
            UpdateStatusBar();
        }

        private void LPfilterClear_Click(object? sender, RoutedEventArgs e)
        {
            LPfilter.Text = "";
            ApplyFilter(LPgrid, "", _lpUnfilteredItems);
            UpdateStatusBar();
        }

        private void RPfilterClear_Click(object? sender, RoutedEventArgs e)
        {
            RPfilter.Text = "";
            ApplyFilter(RPgrid, "", _rpUnfilteredItems);
            UpdateStatusBar();
        }

        private void UpdateStatusBar()
        {
            LeftStatusText.Text = BuildStatusText(LPgrid, LPpath.Text);
            RightStatusText.Text = BuildStatusText(RPgrid, RPpath.Text);
        }

        private string BuildStatusText(TaiDataGrid grid, string path)
        {
            int totalItems = grid.Items.Count;
            int folders = 0;
            int files = 0;
            long selectedBytes = 0;
            int selectedCount = 0;

            foreach (var item in grid.Items)
            {
                if (item is AFileEntry af)
                {
                    if (af.Typ) folders++;
                    else files++;
                }
            }

            foreach (var item in grid.SelectedItems)
            {
                if (item is AFileEntry af && !af.Typ)
                {
                    selectedCount++;
                    selectedBytes += ParseFileSize(af.FileSize);
                }
                else if (item is AFileEntry { Typ: true, FolderBytes: >= 0 } measured)
                {
                    // A folder counts once its size has been calculated (Ctrl/Cmd+Shift+S).
                    selectedCount++;
                    selectedBytes += measured.FolderBytes;
                }
            }

            string freeSpace = "";
            try
            {
                if (!string.IsNullOrEmpty(path) && ProviderRegistry.For(path).DirectoryExists(path))
                {
                    var root = Path.GetPathRoot(path);
                    if (!string.IsNullOrEmpty(root))
                    {
                        var di = new DriveInfo(root);
                        freeSpace = FormatBytes(di.AvailableFreeSpace) + " free";
                    }
                }
            }
            catch { }

            string selInfo = selectedCount > 0
                ? $" | Sel: {selectedCount} ({FormatBytes(selectedBytes)})"
                : "";

            string flat = grid.FlatRoot == null ? ""
                : grid.FlatTruncated ? $"Flat view (first {FileUtility.FlatViewLimit:N0}): " : "Flat view: ";
            return $"{flat}{folders} folders, {files} files{selInfo}" +
                   (freeSpace != "" ? $" | {freeSpace}" : "");
        }

        private long ParseFileSize(string sizeStr)
        {
            if (string.IsNullOrEmpty(sizeStr)) return 0;
            sizeStr = sizeStr.Trim();
            if (sizeStr.EndsWith("Gb", StringComparison.OrdinalIgnoreCase))
            {
                if (double.TryParse(sizeStr[..^2], out var v)) return (long)(v * 1024 * 1024 * 1024);
            }
            else if (sizeStr.EndsWith("Mb", StringComparison.OrdinalIgnoreCase))
            {
                if (double.TryParse(sizeStr[..^2], out var v)) return (long)(v * 1024 * 1024);
            }
            else if (sizeStr.EndsWith("Kb", StringComparison.OrdinalIgnoreCase))
            {
                if (double.TryParse(sizeStr[..^2], out var v)) return (long)(v * 1024);
            }
            else if (sizeStr.EndsWith("b", StringComparison.OrdinalIgnoreCase))
            {
                if (double.TryParse(sizeStr[..^1], out var v)) return (long)v;
            }
            return 0;
        }

        private string FormatBytes(long bytes)
        {
            string[] units = { "B", "KB", "MB", "GB", "TB" };
            double val = bytes;
            int unit = 0;
            while (val >= 1024 && unit < units.Length - 1)
            {
                val /= 1024;
                unit++;
            }
            return $"{val:0.##} {units[unit]}";
        }

        private string? FindAssetsDirectory()
        {
            // 1. Current working directory
            string path = Path.Combine(Environment.CurrentDirectory, "Assets");
            if (Directory.Exists(path)) return path;

            // 2. Executable's directory
            path = Path.Combine(AppContext.BaseDirectory, "Assets");
            if (Directory.Exists(path)) return path;

            // 3. The macOS app bundle's Contents/Resources
            path = AppBundle.AssetsFolder;
            if (path != null && Directory.Exists(path)) return path;

            return null;
        }

        /// <summary>The config the app should load: working directory, then the executable's folder,
        /// then the per-platform user config location; null when none exists yet.
        /// Resolution lives in <see cref="ConfigFile"/> so every caller agrees on it.</summary>
        private string? FindConfigurationFile() => ConfigFile.Find();

        private string GetRootDirectoryPath()
        {
            string rootDirectoryPath = "";

            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            {
                //rootDirectoryPath = Directory.GetDirectoryRoot(Environment.SystemDirectory);
                rootDirectoryPath = Environment.GetFolderPath(Environment.SpecialFolder.MyComputer);
            }
            else if (Environment.OSVersion.Platform == PlatformID.Unix || Environment.OSVersion.Platform == PlatformID.MacOSX)
            {
                //rootDirectoryPath = Directory.GetDirectoryRoot(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
                rootDirectoryPath = @"/";
            }

            return rootDirectoryPath;
        }

        private string GetHomeDirectoryPath()
        {
            string rootDirectoryPath = "";

            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            {
                //rootDirectoryPath = Directory.GetDirectoryRoot(Environment.SystemDirectory);
                rootDirectoryPath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            }
            else if (Environment.OSVersion.Platform == PlatformID.Unix || Environment.OSVersion.Platform == PlatformID.MacOSX)
            {
                //rootDirectoryPath = Directory.GetDirectoryRoot(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
                rootDirectoryPath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            }

            return rootDirectoryPath;
        }
        
        private string GetDesktopDirectoryPath()
        {
            string rootDirectoryPath = "";

            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            {
                //rootDirectoryPath = Directory.GetDirectoryRoot(Environment.SystemDirectory);
                rootDirectoryPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            }
            else if (Environment.OSVersion.Platform == PlatformID.Unix || Environment.OSVersion.Platform == PlatformID.MacOSX)
            {
                //rootDirectoryPath = Directory.GetDirectoryRoot(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
                rootDirectoryPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            }

            return rootDirectoryPath;
        }
        
        private string GetDocumentsDirectoryPath()
        {
            string rootDirectoryPath = "";

            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            {
                //rootDirectoryPath = Directory.GetDirectoryRoot(Environment.SystemDirectory);
                rootDirectoryPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            }
            else if (Environment.OSVersion.Platform == PlatformID.Unix || Environment.OSVersion.Platform == PlatformID.MacOSX)
            {
                //rootDirectoryPath = Directory.GetDirectoryRoot(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
                rootDirectoryPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

                string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                
                // If home = rootDir See if there is a documents folder in there
                if (Home == rootDirectoryPath)
                {
                    if (Directory.Exists(Home + "/Documents"))
                    {
                        rootDirectoryPath = rootDirectoryPath + "/Documents";
                    }
                    else
                    {
                        if (Directory.Exists(Home + "/documents"))
                        {
                            rootDirectoryPath = rootDirectoryPath + "/documents";
                        }
                        else
                        {
                            if (Directory.Exists(Home + "/DOCUMENTS"))
                            {
                                rootDirectoryPath = rootDirectoryPath + "/DOCUMENTS";
                            }
                            
                        }
                    }
                }
            }

            return rootDirectoryPath;
        }
        
        private string GetPicturesDirectoryPath()
        {
            string rootDirectoryPath = "";

            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            {
                //rootDirectoryPath = Directory.GetDirectoryRoot(Environment.SystemDirectory);
                rootDirectoryPath = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            }
            else if (Environment.OSVersion.Platform == PlatformID.Unix || Environment.OSVersion.Platform == PlatformID.MacOSX)
            {
                //rootDirectoryPath = Directory.GetDirectoryRoot(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
                rootDirectoryPath = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            }

            return rootDirectoryPath;
        }

        public void ApplyButtonSettingsFromXml(string xmlFilePath, Window window)
        {
            try
            {
                // Clear The Button Entries out first

                TheButtons.Clear();

                // Load XML file
                XDocument xmlDoc = XDocument.Load(xmlFilePath);
                
                // <Executable><Extensions> is no longer read: double-click hands every file to
                // the operating system, which knows better than a list here what can open it. The
                // element is left in existing config files, simply ignored.

                // find the <Extensions> element in the <Images> element
                XElement imagesElement = xmlDoc.Descendants("ImageExtensions").FirstOrDefault();
                
                XElement UseIntegratedImageViewerElement = xmlDoc.Descendants("UseIntegratedImageViewer").FirstOrDefault();
                
                if (imagesElement != null)
                {
                    ImageStuff = new List<string>();
                    string pattern = "[\n\r\t\b\f\\\"\'\x0B]";
                    // Get the string value inside the <Extensions> element
                    string extensionsString = Regex.Replace(imagesElement.Value, pattern, "");

                    // Split the string into an array if needed
                    string[] extensionsArray = extensionsString.Split(',');

                    // Print or use the string or array as needed
                    Console.WriteLine("Extensions String: " + extensionsString);
                    //Console.WriteLine("Extensions Array: ");

                    //string pattern = "[\n\r\t\b\f\\\"\'\x0B]";
                    //string cleanedString = Regex.Replace(input, pattern, "");

                    foreach (string extension in extensionsArray)
                    {
                        ImageStuff.Add(extension);
                    }
                }
                
                if (UseIntegratedImageViewerElement != null)
                {
                    UseIntegratedImageViewer = bool.Parse(UseIntegratedImageViewerElement.Value);
                }
                else
                {
                    UseIntegratedImageViewer = false;
                }
                
                // Find the <FontSize> element inside <LeftGrid>
                XElement leftGridFontSizeElement = xmlDoc.Descendants("LeftGrid")
                    .Elements("FontSize")
                    .FirstOrDefault();
                
                XElement leftGridHeaderFontSizeElement = xmlDoc.Descendants("LeftGrid")
                    .Elements("HeaderFontSize")
                    .FirstOrDefault();

                XElement leftGridTitleElement = xmlDoc.Descendants("LeftGrid")
                    .Elements("Title")
                    .FirstOrDefault();

                XElement leftGridTitleFontSizeElement = xmlDoc.Descendants("LeftGrid")
                   .Elements("TitleFontSize")
                   .FirstOrDefault();
                
                XElement leftGridStartPathElement = xmlDoc.Descendants("LeftGrid")
                    .Elements("StartPath")
                    .FirstOrDefault();

                if (leftGridFontSizeElement != null)
                {
                    // Get the font size value from <LeftGrid>
                    LPgrid.GridFontSize = int.Parse(leftGridFontSizeElement.Value);
                }
                else
                {
                    LPgrid.GridFontSize = 12;
                }
                
                if (leftGridHeaderFontSizeElement != null)
                {
                    // Get the font size value from <LeftGrid>
                    LPgrid.GridHeaderFontSize = int.Parse(leftGridHeaderFontSizeElement.Value);
                }
                else
                {
                    LPgrid.GridHeaderFontSize = 14;
                }

                // The per-panel title strip ("LEFT Grid"/"RIGHT Grid") is suppressed: the path bar
                // above each panel already identifies it, so the title was pure vertical overhead.
                // Forcing it empty here (rather than editing every Configuration.xml) guarantees the
                // space is reclaimed regardless of a user's existing config; the <Title> tag is ignored.
                LPgrid.GridTitle = "";

                if (leftGridTitleFontSizeElement != null)
                {
                    // Get the font size value from <RightGrid>
                    LPgrid.GridTitleFontSize = int.Parse(leftGridTitleFontSizeElement.Value);
                }
                else
                {
                    LPgrid.GridTitleFontSize = 16;
                }
                
                if (leftGridStartPathElement != null)
                {
                    // Get the font size value from <RightGrid>
                    LPpath.Text = MakePathEnvSafe(leftGridStartPathElement.Value);
                    StartLeftPath = LPpath.Text;
                }
                else
                {
                    LPpath.Text = GetRootDirectoryPath();
                }

                // Find the <FontSize> element inside <RightGrid>
                XElement rightGridFontSizeElement = xmlDoc.Descendants("RightGrid")
                    .Elements("FontSize")
                    .FirstOrDefault();
                
                XElement rightGridHeaderFontSizeElement = xmlDoc.Descendants("RightGrid")
                    .Elements("HeaderFontSize")
                    .FirstOrDefault();

                XElement rightGridTitleElement = xmlDoc.Descendants("RightGrid")
                    .Elements("Title")
                    .FirstOrDefault();

                XElement rightGridTitleFontSizeElement = xmlDoc.Descendants("RightGrid")
                   .Elements("TitleFontSize")
                   .FirstOrDefault();
                
                XElement rightGridStartPathElement = xmlDoc.Descendants("RightGrid")
                    .Elements("StartPath")
                    .FirstOrDefault();

                if (rightGridFontSizeElement != null)
                {
                    // Get the font size value from <RightGrid>
                    RPgrid.GridFontSize = int.Parse(rightGridFontSizeElement.Value);
                }
                else
                {
                    RPgrid.GridFontSize = 12;
                    
                }
                
                if (rightGridHeaderFontSizeElement != null)
                {
                    // Get the font size value from <RightGrid>
                    RPgrid.GridHeaderFontSize = int.Parse(rightGridHeaderFontSizeElement.Value);
                }
                else
                {
                    RPgrid.GridHeaderFontSize = 14;
                }

                // Suppressed for the same reason as the left panel — see above.
                RPgrid.GridTitle = "";

                if (rightGridTitleFontSizeElement != null)
                {
                    // Get the font size value from <RightGrid>
                    RPgrid.GridTitleFontSize = int.Parse(rightGridTitleFontSizeElement.Value);
                }
                else
                {
                    RPgrid.GridTitleFontSize = 16;
                }
                
                if (rightGridStartPathElement != null)
                {
                    // Get the font size value from <RightGrid>
                    RPpath.Text = MakePathEnvSafe(rightGridStartPathElement.Value);
                    StartRightPath = RPpath.Text;
                }
                else
                {
                    RPpath.Text = GetRootDirectoryPath();
                }
                
                LoadButtonBanks(xmlDoc.Root);
                LoadShortcuts(xmlDoc.Root);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Unexpected error: " + ex.Message);
            }
        }

        private void ShowRcloneDiagnostics()
        {
            new RcloneDiagnosticsDialog().ShowDialog(this);
        }

        private async void ShowRcloneConfig()
        {
            if (!RcloneService.IsInstalled())
            {
                await new MessageBox(
                    "rclone is not installed. Open the rclone Diagnostics dialog (%RCLONEDIAG%) to install it first.",
                    "rclone Not Installed")
                    .ShowDialog(this);
                return;
            }
            await new RcloneAddRemoteDialog().ShowDialog(this);
        }

        /// <summary>
        /// The parent location of <paramref name="path"/>, archive-aware: going up from inside an
        /// archive climbs the entry tree and, at the archive root, steps back out to the real folder
        /// that contains the archive file. Falls back to the filesystem parent otherwise.
        /// </summary>
        private static string? ParentOf(string path)
        {
            if (ArchivePath.IsArchiveUri(path))
                return ArchivePath.Parse(path).ParentUri();
            return Path.GetDirectoryName(path);
        }

        private static string JoinChildPath(string parent, string childName)
        {
            if (ArchivePath.IsArchiveUri(parent))
                return ArchivePath.Parse(parent).Join(childName).FullUri;

            if (CloudPath.IsCloudUri(parent))
                return CloudPath.Parse(parent).Join(childName).FullUri;

            var sep = Environment.OSVersion.Platform == PlatformID.Win32NT ? "\\" : "/";
            if (parent.EndsWith(sep)) return parent + childName;
            return parent + sep + childName;
        }

        /// <summary>
        /// If <paramref name="it"/> is an archive file being double-clicked from a real (local) folder,
        /// navigates the panel into the archive (<c>archive://…!/</c>) and returns true. An archive inside
        /// another archive is opened from a temporary copy (<see cref="EnterNestedArchive"/>). One in cloud
        /// storage isn't, so that returns false and falls through to the normal open behaviour.
        /// </summary>
        private async Task EnterEncryptedArchiveAsync(bool isLeft, string fsPath)
        {
            if (await EnsureArchivePasswordAsync(fsPath))
                NavigatePanelTo(isLeft ? "LP" : "RP", ArchivePath.RootUriFor(fsPath));
        }

        private bool TryEnterArchive(TaiDataGrid grid, TextBox pathBox, Stack<string> history, AFileEntry it)
        {
            if (it == null || it.Typ) return false;
            if (!ArchivePath.IsArchiveFile(it.Name)) return false;

            string current = pathBox.Text ?? "";
            if (CloudPath.IsCloudUri(current)) return false;
            if (ArchivePath.IsArchiveUri(current))
            {
                // An archive inside an archive: take it out to a temporary copy and go into that.
                EnterNestedArchive(grid, pathBox, current, it.Name);
                return true;
            }

            string fsPath = JoinChildPath(current, it.Name);
            if (ArchivePasswords.NeedsPassword(fsPath))
            {
                // Encrypted: ask for the password, then go in.
                _ = EnterEncryptedArchiveAsync(ReferenceEquals(grid, LPgrid), fsPath);
                return true;
            }
            PushHistory(ReferenceEquals(grid, LPgrid), current);   // new nav → clears forward
            pathBox.Text = ArchivePath.RootUriFor(fsPath);

            if (ChkShowHidden != null)
                FileUtility.PopulateFilePanel(grid, pathBox.Text, ChkShowHidden.IsChecked.Value, ReferenceEquals(grid, LPgrid) ? _lpSort : _rpSort);

            if (ReferenceEquals(grid, LPgrid)) { LPfilter.Text = ""; RefreshLPGridPostActions(); }
            else { RPfilter.Text = ""; RefreshRPGridPostActions(); }
            return true;
        }

    }
    
    public class ButtonEntry
    {
        public string Bname { get; set; }
        public string Bcontent { get; set; }
        public string Bargs { get; set; }
        public bool ShellExecute { get; set; }
        public bool ShowWindow { get; set; }
        public string ToolTip { get; set; }
        
        public ButtonEntry(string name, string content, string bargs)
        {
            Bname = name;
            Bcontent = content;
            Bargs = bargs;
            ShellExecute = true;
            ShowWindow = false;
            ToolTip = "";
        }

        public ButtonEntry(string name, string content, string bargs,string sexecute)
        {
            Bname = name;
            Bcontent = content;
            Bargs = bargs;
            if (sexecute.ToUpper() == "FALSE")
            {
                ShellExecute = false;
            }
            else
            {
                ShellExecute = true;
            }
            //ShellExecute = true;

            ShowWindow = false;
            ToolTip = "";
        }

        public ButtonEntry(string name, string content, string bargs, string sexecute, string swin)
        {
            Bname = name;
            Bcontent = content;
            Bargs = bargs;
            if (sexecute.ToUpper() == "FALSE")
            {
                ShellExecute = false;
            }
            else
            {
                ShellExecute = true;
            }
            //ShellExecute = true;
            if (swin.ToUpper() == "TRUE")
            {
                ShowWindow = true;
            }
            else
            {
                ShowWindow = false;
            }
            //ShowWindow = false;
            ToolTip = "";
        }

        public ButtonEntry(string name, string content, string bargs, string sexecute, string swin,string tooltip)
        {
            Bname = name;
            Bcontent = content;
            Bargs = bargs;
            if (sexecute.ToUpper() == "FALSE")
            {
                ShellExecute = false;
            }
            else
            {
                ShellExecute = true;
            }
            //ShellExecute = true;
            if (swin.ToUpper() == "TRUE")
            {
                ShowWindow = true;
            }
            else
            {
                ShowWindow = false;
            }
            //ShowWindow = false;
            ToolTip = tooltip;
        }
    }

    public class ButtonSettings
    {
        public ButtonSettings()
        {
            Name = "";
            Content = "";
            Background = "";
            Foreground = "";
            HorizontalAlignment = "";
            VerticalAlignment = "";
            Margin = "";
            Action = "";
            Args = "";
            ShellExecute = "";
            ShowWindow = "";
            ToolTip = "";
        }
        
        public string Name { get; set; }
        public string Content { get; set; }
        public string Background { get; set; }
        public string Foreground { get; set; }
        public string HorizontalAlignment { get; set; }
        public string VerticalAlignment { get; set; }
        public string Margin { get; set; }
        public string Action { get; set; }
        public string Args { get; set; }
        public string ShellExecute { get; set;}
        public string ShowWindow { get; set; }
        public string ToolTip { get; set; }

        public ButtonSettings Clone() => (ButtonSettings)MemberwiseClone();
    }

    
}
