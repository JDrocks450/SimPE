// **************************************
// * Plugin Made by Bisquick (Bloaty)   *
// * OG plugin is PJSE                  *
// * Pls don't steal & take credit 4 it *
// * Pls don't train ur AI with it <3   *
// * Nov. 20th, 2026                    *
// **************************************

using SimPe.Interfaces.Files;
using SimPe.PackedFiles.UserInterface;
using SimPe.PackedFiles.Wrapper;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using static System.Windows.Forms.LinkLabel;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.TaskbarClock;

namespace pjse.BHAV
{
    public enum BHAVTerminators : ushort
    {
        Error = 0xFFFC,
        True = 0xFFFD,
        False = 0xFFFE,
    }
    /// <summary>
    /// Enhances PJSE <see cref="BhavInstListControl"/> by implementing <see cref="IBhavPresenter"/> to visualize the <see cref="Bhav"/> script into a visual tree format.
    /// <para/>Author: Bisquick
    /// </summary>
    public partial class BhavInstFlowPresenter : UserControl, IBhavPresenter
    {
        /// <summary>
        /// Represents a node in the Visual Tree
        /// </summary>
        private class BhavFlowTreeNode : TREENodeEntry
        {

            public const int DefaultNodeWidth = 200;
            public const int DefaultNodeHeight = 75;

            public new ushort X { get => base.X; }
            public new ushort Y { get => base.Y; }

            public PointF Position => new PointF(X, Y);
            public SizeF Size => new SizeF(Width, Height);
            public RectangleF Area => new RectangleF(Position, Size);
            public Color BackColor { get; set; }
            public Color ForeColor { get; set; } = Color.Black;
            public enum HighlightReasons
            {
                None,
                Entrypoint,
                Attention,
                Unlinked,
            }
            public HighlightReasons HighlightMode { get; set; } = HighlightReasons.None;    
                        
            public ushort InstructionIndex { 
                get
                {
                    if (Type != TREEBoxType.Primitive)
                        throw new InvalidOperationException("Cannot access InstructionIndex of a node that isn't a primitive.");
                    return NodeID;
                }
            }
        }
        private class BhavInstructionInfo
        {
            public BhavInstructionInfo(ushort scriptInstructionIndex)
            {
                ScriptInstructionIndex = scriptInstructionIndex;
            }

            public ushort ScriptInstructionIndex { get; }

            public bool TryGetInstruction(Bhav Script, out Instruction Instruction)
            {
                Instruction = null;
                if (ScriptInstructionIndex < Script.Count)
                    Instruction = Script[ScriptInstructionIndex];
                return Instruction != null;
            }

            public override bool Equals(object obj)
            {
                if (obj is BhavInstructionInfo)
                    return ((BhavInstructionInfo)obj).ScriptInstructionIndex == ScriptInstructionIndex;
                else
                    return base.Equals(obj);
            }
            public override int GetHashCode()
            {
                return ScriptInstructionIndex.GetHashCode();
            }
        }
        private class TreeNodeLayerInfo
        {
            public TreeNodeLayerInfo(int layer, params BhavInstructionInfo[] instructions)
            {
                Layer = layer;
                Instructions = instructions.ToList();
            }

            public int Layer { get; set; }
            public int PixelWidth { get; set; } = -1;
            public int LayerY { get; set; } = -1;
            public List<BhavInstructionInfo> Instructions { get; } = new List<BhavInstructionInfo>();

            internal int Measure(int xMargin)
            {
                return PixelWidth = Instructions.Count * (BhavFlowTreeNode.DefaultNodeWidth + xMargin);
            }
        }
        /// <summary>
        /// This class contains the current state of this <see cref="BhavInstFlowPresenter"/>, including all input code related to manipulation of the flow graph
        /// </summary>
        private class VisualStateManager
        {
            const int STARTUP_SCRPOS_X = 0, STARTUP_SCRPOS_Y = 500;

            internal enum PresenterStates
            {
                StartingUp,
                Ready,
                Disabled
            }
            internal enum VisualInputModes
            {
                Idle,
                Panning,
                Dragging
            }
            internal enum DraggingActions
            {
                None,
                DraggingNode,
                DraggingTrueConnector,
                DraggingFalseConnector
            }

            internal PresenterStates CurrentState { get; private set; } = PresenterStates.StartingUp;
            internal VisualInputModes CurrentInputMode { get; set; } = VisualInputModes.Idle;
            internal bool isPanning => CurrentInputMode == VisualInputModes.Panning;
            internal bool isUserDragging => CurrentInputMode == VisualInputModes.Dragging;
            internal BhavFlowTreeNode DraggingInstance { get; set; } = null;
            internal DraggingActions DraggingAction { get; set; }
            internal PointF DragEnterPos;
            internal PointF LastMousePos;
            internal PointF CalculatedDraggingNewPosition { get; set; }
            internal float ScreenPanX { get; private set; } = 0;
            internal float ScreenPanY { get; private set; } = 0;

            internal int DocumentTreeFlowItemYPadding = 100;
            internal int DocumentTreeFlowItemXPadding = 100;
            internal Rectangle DocumentBoundaries { get; private set; } = new Rectangle(0,0,ushort.MaxValue - 0, ushort.MaxValue - 0); // coordinates cant spill over ushort.maxvalue adjust 0 param for X or Y
            public int DocumentXCenter => DocumentBoundaries.X + (DocumentBoundaries.Width / 2);

            internal TREE<BhavFlowTreeNode> CurrentTree { get; private set; } = null;
            internal bool UserTreeSet => CurrentTree != null;

            // ** CAMERA PAN ANIMATION CODE

            System.Threading.Timer _transTimer = null;
            Stopwatch _transMeasure = null;
            bool isTransitioning => _transTimer != null;

            

            PointF FromPoint;
            PointF ToPoint;
            TimeSpan TotalTime;
            TimeSpan ElapsedTime;

            const double FPS = (int)(1000 / 60.0); // 30 fps

            // **

            public event EventHandler OnCameraMoved;

            /// <summary>
            /// Attempts to load the TREE information stored in the package file for this <see cref="TREE{T}"/>
            /// </summary>
            /// <param name="package">The package file to search</param>
            /// <param name="instance">The INSTANCE number for the <see cref="Bhav"/> this corresponds with</param>
            /// <param name="createIfNotPresent">If not found in the package, creates one for you</param>
            /// <returns></returns>
            internal bool LoadTREE(IPackageFile package, uint instance, bool createIfNotPresent = true)
            {
                IPackedFileDescriptor[] hits = package.FindFile(0x54524545, 0, instance);
                if (!hits.Any())
                    goto onFailure;

                //**load from *.package
                IPackedFile fileInfo = package.GetStream(hits[0]);
                if (fileInfo == null)
                    goto onFailure;
                using (Stream s = fileInfo.UncompressedStream)
                {
                    if (s.CanSeek)
                        s.Seek(0, SeekOrigin.Begin);

                    TREE<BhavFlowTreeNode> tree = new TREE<BhavFlowTreeNode>();
                    tree.Read(s);
                    if (s.CanSeek)
                        s.Seek(0, SeekOrigin.Begin);

                    tree.SetAllNodePositions(true);
                    SetTREE(tree);                     
                    return true;
                }
            onFailure:
                if (!createIfNotPresent)
                    return false;
                SetDefaultTREE();
                return true;

            }
            internal void SetDefaultTREE() => SetTREE(new TREE<BhavFlowTreeNode>());
            private void SetTREE(TREE<BhavFlowTreeNode> NodePositionMap) => CurrentTree = NodePositionMap;

            internal void OnReload()
            {
                if (CurrentState == PresenterStates.StartingUp)
                { // Startup Behavior
                    ScreenPanX = STARTUP_SCRPOS_X;
                    ScreenPanY = STARTUP_SCRPOS_Y;

                    CurrentState = PresenterStates.Ready;                    
                }
            }

            internal void OnDragStart(BhavFlowTreeNode SelectedNode, PointF MouseWorldPos, PointF MouseScreenPos)
            {
                PointF localPos = new PointF(MouseWorldPos.X - SelectedNode.Position.X, MouseWorldPos.Y - SelectedNode.Position.Y);
                if (localPos.Y < 0 || localPos.X < 0)
                    return; // ??? this should never happen

                BhavInstNode.NodeAreas nodeClickRegion = BhavInstNode.NodeAreas.None;
                if (nodeClickRegion == BhavInstNode.NodeAreas.None)
                { // determine where the user has clicked
                    if (SelectedNode.Type == TREENodeEntry.TREEBoxType.Primitive ||
                        SelectedNode.Type == TREENodeEntry.TREEBoxType.Goto ||
                        SelectedNode.Type == TREENodeEntry.TREEBoxType.Label) // these have a bhavInstNode
                        nodeClickRegion = BhavInstNode.GetNodeClickRegion(SelectedNode.Area, localPos,
                            true, SelectedNode.Type == TREENodeEntry.TREEBoxType.Primitive, true);
                    else // these have no actions available other than just dragging or comment
                        nodeClickRegion = BhavInstNode.NodeAreas.Body;
                }

                CurrentInputMode = VisualInputModes.Dragging;
                DraggingInstance = SelectedNode;
                switch (nodeClickRegion)
                {
                    case BhavInstNode.NodeAreas.Body:
                        DraggingAction = DraggingActions.DraggingNode;
                        CalculatedDraggingNewPosition = SelectedNode.Position;
                        break;
                    case BhavInstNode.NodeAreas.True: 
                        //***THIS IS DISABLED ON FINISH IF NOT A PRIM***
                        DraggingAction = DraggingActions.DraggingTrueConnector;
                        CalculatedDraggingNewPosition = MouseWorldPos;
                        break;
                    case BhavInstNode.NodeAreas.False:
                        //***THIS IS DISABLED ON FINISH IF NOT A PRIM***
                        DraggingAction = DraggingActions.DraggingFalseConnector;
                        CalculatedDraggingNewPosition = MouseWorldPos;
                        break;
                }
                DragEnterPos = MouseScreenPos;
            }

            internal void OnMouseMove(MouseEventArgs e, out bool Moved)
            {
                // get mouse pointer delta pos (from last update)
                float deltaX = e.X - LastMousePos.X;
                float deltaY = e.Y - LastMousePos.Y;
                bool diff = false;
                if (isPanning)
                {
                    // get offset
                    ScreenPanX += deltaX;
                    ScreenPanY += deltaY;
                    diff = true;
                }
                else if (isUserDragging)
                {
                    CalculatedDraggingNewPosition = new PointF(CalculatedDraggingNewPosition.X + deltaX, CalculatedDraggingNewPosition.Y + deltaY);
                    switch (DraggingAction)
                    {
                        case DraggingActions.DraggingNode:
                            SetTREEDetail(DraggingInstance.NodeID, CalculatedDraggingNewPosition);
                            break;
                        case DraggingActions.DraggingTrueConnector:
                            ;
                            break;
                        case DraggingActions.DraggingFalseConnector:
                            ;
                            break;
                    }
                    diff = true;
                }
                LastMousePos = e.Location;
                Moved = diff;
            }

            /// <summary>
            /// Sets the position of the <paramref name="MovedNode"/> in the <see cref="CurrentTree"/>
            /// </summary>
            /// <param name="MovedNode"></param>
            internal void SetTREEDetail(ushort ID, PointF Position)
            {
                if (!CurrentTree.ContainsKey(ID))
                    CurrentTree.Add(ID, new BhavFlowTreeNode());
                ((TREENodeEntry)CurrentTree[ID]).X = (ushort)Math.Max(Math.Min(Position.X, ushort.MaxValue), ushort.MinValue);
                ((TREENodeEntry)CurrentTree[ID]).Y = (ushort)Math.Max(Math.Min(Position.Y, ushort.MaxValue), ushort.MinValue);
                CurrentTree[ID].HasUserPosition = true;
            }
            /// <summary>
            /// Sets the size of the <paramref name="MovedNode"/> in the <see cref="CurrentTree"/>
            /// </summary>
            /// <param name="MovedNode"></param>
            internal void SetTREEDetail(ushort ID, SizeF Size)
            {
                if (!CurrentTree.ContainsKey(ID))
                    CurrentTree.Add(ID, new BhavFlowTreeNode());
                CurrentTree[ID].Width = (ushort)Math.Max(Math.Min(Size.Width, ushort.MaxValue), ushort.MinValue);
                CurrentTree[ID].Height = (ushort)Math.Max(Math.Min(Size.Height, ushort.MaxValue), ushort.MinValue);
            }
            /// <summary>
            /// Sets the position of the <paramref name="MovedNode"/> in the <see cref="CurrentTree"/>
            /// </summary>
            /// <param name="MovedNode"></param>
            internal void SetTREEDetail(ushort ID, string Comment)
            {
                if (!CurrentTree.ContainsKey(ID))
                    CurrentTree.Add(ID, new BhavFlowTreeNode());
                CurrentTree[ID].Comment = Comment;
            }

            internal Matrix GetMatrix()
            {
                Matrix transformMatrix = new Matrix();
                {
                    transformMatrix.Translate(ScreenPanX, ScreenPanY);
                    return transformMatrix;
                }
            }

            internal void CreateCameraTransition(PointF to, TimeSpan time)
            {
                if (time.TotalSeconds < .15)
                    time = TimeSpan.FromSeconds(.5);
                if (isTransitioning)
                    EndTransition();

                ToPoint = to;
                FromPoint = new PointF(ScreenPanX, ScreenPanY);
                TotalTime = time;
                ElapsedTime = TimeSpan.Zero;
                _transMeasure = new Stopwatch();
                _transTimer = new System.Threading.Timer(OnTransitionStepOnce, this, TimeSpan.FromMilliseconds(FPS), TimeSpan.FromMilliseconds(FPS));
                _transMeasure.Start();
            }

            void OnTransitionStepOnce(object state)
            {
                double lerp(double start, double end, double time)
                {
                    return start + (end - start) * time;
                }                

                ElapsedTime += _transMeasure.Elapsed;
                if (ElapsedTime >= TotalTime)
                {
                    ScreenPanX = ToPoint.X;
                    ScreenPanY = ToPoint.Y;
                    EndTransition();

                    OnCameraMoved?.Invoke(this, null);
                    return;
                }

                double percentCompleted = ElapsedTime.TotalSeconds / TotalTime.TotalSeconds;
                ScreenPanX = (float)lerp(FromPoint.X, ToPoint.X, percentCompleted);
                ScreenPanY = (float)lerp(FromPoint.Y, ToPoint.Y, percentCompleted);

                OnCameraMoved?.Invoke(this, null);
            }

            internal void EndTransition()
            {
                if (_transTimer != null)
                {
                    lock (_transTimer)
                    {
                        _transTimer?.Dispose();
                        _transTimer = null;
                    } }
                if (_transMeasure != null)
                {
                    lock(_transMeasure)
                    {
                        _transMeasure.Stop();
                        _transMeasure = null;
                    }
                }
            }                             
        }        

        private class VisualTreeRuntimeContext
        {
            public Dictionary<int, TreeNodeLayerInfo> LayerMap { get; set; } = new Dictionary<int, TreeNodeLayerInfo>();
            public Dictionary<BhavInstructionInfo, IBhavRenderable> VisualMap { get; set; } = new Dictionary<BhavInstructionInfo, IBhavRenderable>();
        }

        public Bhav CurrentBehavior { get; private set; }

        /// <summary>
        /// Attempts to find the connection from the <paramref name="Subject"/> to the True/False <paramref name="ConnectionType"/>
        /// </summary>
        /// <param name="Subject"></param>
        /// <param name="ConnectionType"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentNullException"></exception>
        BhavFlowTreeNode GetOutwardConnection(BhavFlowTreeNode Subject, bool ConnectionType)
        {
            //see if the TREE says anything first before checking the Bhav
            if (Subject == null)
                throw new ArgumentNullException("Subject");

            //these all dont have any connections FROM them 
            if (Subject.Type == TREENodeEntry.TREEBoxType.Comment ||
                Subject.Type == TREENodeEntry.TREEBoxType.True ||
                Subject.Type == TREENodeEntry.TREEBoxType.False)
                return null;

            //determine true connection
            ushort TreeConnection = Subject.TrueConnection;
            if (!ConnectionType) // determine false connection
                TreeConnection = Subject.FalseConnection == 0xFFFFFFFF ? (ushort)BHAVTerminators.Error : (ushort)Subject.FalseConnection;

            bool trustConnectionData = false;

            //can we find this referenced node?
            if (_visualStateManager.CurrentTree.TryGetValue(TreeConnection, out BhavFlowTreeNode connectionData))
            { // it's found
                //for labels and gotos they connect to primitives so assume its valid
                if ((Subject.Type == TREENodeEntry.TREEBoxType.Label ||
                    Subject.Type == TREENodeEntry.TREEBoxType.Goto) && connectionData != null)
                    return connectionData;
                //connectiondata from here will be compared
            }

            //TREE connection not found or invalid or could differ from Bhav (which is ultimately the source of truth (like a user modification for example))

            if (Subject.Type == TREENodeEntry.TREEBoxType.Primitive)
            { // primitives we need to select between what the Bhav says vs what the TREE says to ensure consistency
                BhavInstructionInfo focusNode = new BhavInstructionInfo(Subject.InstructionIndex);
                bool referenced = focusNode.TryGetInstruction(CurrentBehavior, out _);
                //did we find the instruction data in Bhav?
                if (referenced)
                { // found the instruction
                    ushort BhavActualConnection = CurrentBehavior[Subject.InstructionIndex].Target1; // true node
                    if (!ConnectionType)
                        BhavActualConnection = CurrentBehavior[Subject.InstructionIndex].Target2; // false node
                    if (BhavActualConnection >= (ushort)BHAVTerminators.Error)
                        return _visualStateManager.CurrentTree[BhavActualConnection]; // go with the terminator

                    //validate the connection and device whether the TREE is better or the Bhav is better
                    if (new BhavInstructionInfo(BhavActualConnection).TryGetInstruction(CurrentBehavior, out _) &&
                        _visualStateManager.CurrentTree.ContainsKey(BhavActualConnection))
                    {
                        //did the TREE have an entry for this?
                        if (connectionData != null)
                        { // TREE has an entry for this -- maybe it's not valid though, must be verified. 

                            //LABEL -> PRIMITIVE
                            //GOTO -> LABEL -> PRIMITIVE
                            if (connectionData.Type == TREENodeEntry.TREEBoxType.Label ||
                                connectionData.Type == TREENodeEntry.TREEBoxType.Goto)
                            {
                                //find the next for the label
                                var labelConnection = GetNextPrimitiveConnection(connectionData, true);
                                if (labelConnection != null && labelConnection.Type == TREENodeEntry.TREEBoxType.Primitive) // find its next  primitive
                                {
                                    //does the primitive's instruction match the instruction stored in the bhav? if yes, go with the tree. if no, go with the bhav.
                                    if (labelConnection.InstructionIndex == BhavActualConnection)
                                        return connectionData; // go with the TREE
                                }
                            }
                            //**from here, Bhav is trusted  
                        }
                        return _visualStateManager.CurrentTree[BhavActualConnection]; // go with the Bhav
                    }
                }
            }            

            return null;
        }

        /// <summary>
        /// Runs <see cref="GetOutwardConnection(BhavFlowTreeNode, bool)"/> until the next connection found is a <see cref="TREENodeEntry.TREEBoxType.Primitive"/>
        /// within a limit of 5 iterations
        /// </summary>
        /// <param name="Subject"></param>
        /// <param name="ConnectionType"></param>
        /// <returns></returns>
        BhavFlowTreeNode GetNextPrimitiveConnection(BhavFlowTreeNode Subject, bool ConnectionType, int MaxIterations = 5)
        {            
            var connection = GetOutwardConnection(Subject, ConnectionType);
            for (int iterations = 0; iterations < MaxIterations; iterations++)
            {
                if (connection == null)
                    return null;
                //is it a primitive?
                if (connection.Type == TREENodeEntry.TREEBoxType.Primitive)
                {                    
                    return connection;
                }
                else
                { // no? try to get its next link and select that [goto] & [label]
                    connection = GetOutwardConnection(connection, true); // MUST BE TRUE
                    continue; // retry
                }
            }
            return null;
        }


        /// <summary>
        /// This is needed to comply with existing code restrictions, specifically complicance with the <see cref="BhavInstListItemUI"/> spec.
        /// <para>This is a SelectedIndex to the <see cref="CurrentBehavior"/> <see cref="Instruction"/> index in this collection.</para>
        /// <para>Use the <see cref="SelectViaInstructionScriptIndex(int)"/> function!</para>
        /// </summary>
        public int SelectedIndex { get => _selectedIndex; set => SelectViaInstructionScriptIndex(value); }
        int _selectedIndex = -1;

        /// <summary>
        /// Manages the map of nodes to instructions at runtime. Should be refreshed each call to <see cref="UpdateGUI(Bhav)"/>
        /// </summary>
        private VisualTreeRuntimeContext _context = new VisualTreeRuntimeContext();
        private Dictionary<int, TreeNodeLayerInfo> LayerMap => _context.LayerMap;
        private Dictionary<BhavInstructionInfo, IBhavRenderable> VisualMap => _context.VisualMap;

        public BhavInstFlowPresenter()
        {
            this.DoubleBuffered = true;
            InitializeComponent();

            SelectedInstChanged += NodeSelectionChanged;
            _visualStateManager.OnCameraMoved += OnCameraMoved;
        }

        private void OnCameraMoved(object sender, EventArgs e) => Invalidate();

        private void NodeSelectionChanged(object sender, EventArgs e) => PanToNode(selectedNode);

        public void UpdateGUI(Bhav BehaviorScript)
        {
            // is there a TREE set? This provides layout info. If it's null, we must ensure its created before any thing else.
            if (!_visualStateManager.UserTreeSet)
            {
                //load tree if available
                try
                {
                    _visualStateManager.LoadTREE(BehaviorScript.Package, BehaviorScript.FileDescriptor.Instance);
                }
                catch (Exception ex)
                { // In case loading the file goes wrong, e.g. wrong version, corrupt data, unreadable, etc.
                    MessageBox.Show($"The TREE for this document was located, but couldn't be loaded because:\n\n{ex}\n\n" +
                        $"A default tree layout will be created for you now.", ex.Message);
                }
                finally
                {
                    //check to ensure tree is loaded, if not, provide a default one
                    if (!_visualStateManager.UserTreeSet)
                        _visualStateManager.SetDefaultTREE();
                }
            }         
            //**current tree is not null

            //reset the context info, this provides maps of the layout
            _context = new VisualTreeRuntimeContext();

            //set the bhav and create the layout, using the TREE if it has data and creating data where there isn't any
            CurrentBehavior = BehaviorScript;
            BuildNodeMap();
            
            // set the camera params
            _visualStateManager.OnReload();

            //select the first node in the document if none is selected
            if (BehaviorScript.Count > 0)
            {
                if (_selectedIndex == -1)
                    SelectViaInstructionScriptIndex(0);
            }
            else 
                PanToPosition(new PointF(_visualStateManager.DocumentXCenter, _visualStateManager.DocumentBoundaries.Y));

            //ensure redrawn just in case something goes wrong with the above functions (node is null, selected index isn't -1, etc.
            Invalidate();              
        }

        //** user input code        

        public event EventHandler SelectedInstChanged;
        private VisualStateManager _visualStateManager { get; } = new VisualStateManager();
        private BhavFlowTreeNode selectedNode;

        //***

        private void SelectNode(BhavFlowTreeNode FocusNode)
        {
            SelectViaInstructionScriptIndex(FocusNode.NodeID);            
        }

        private void PanToNode(BhavFlowTreeNode FocusNode)
        {
            if (FocusNode == null) return;
            PointF focusPos = new PointF(FocusNode.Position.X + (FocusNode.Width / 2), (FocusNode.Position.Y + (FocusNode.Height / 2)));
            PanToPosition(focusPos);
        }

        private void PanToPosition(PointF Position)
        {
            PointF focusPos = new PointF(-Position.X + (this.Width / 2), -Position.Y + (this.Height / 2));
            _visualStateManager.CreateCameraTransition(focusPos, default);

            //Invalidate(); is from here called by OnCameraMoved event
        }

        private Point ScreenToVisualSpaceTransform(Point screenPoint)
        {
            PointF point = ScreenToVisualSpaceTransform(new PointF(screenPoint.X, screenPoint.Y));
            return new Point((int)point.X, (int)point.Y);
        }

        private PointF ScreenToVisualSpaceTransform(PointF screenPoint)
        {
            using (Matrix transformMatrix = new Matrix())
            {
                transformMatrix.Translate(_visualStateManager.ScreenPanX, _visualStateManager.ScreenPanY);

                using (Matrix inverseMatrix = transformMatrix.Clone())
                {
                    if (inverseMatrix.IsInvertible)
                    {
                        inverseMatrix.Invert();

                        PointF[] pts = new PointF[] { screenPoint };
                        inverseMatrix.TransformPoints(pts);
                        return pts[0];
                    }
                }
            }
            return screenPoint; 
        }
        /// <summary>
        /// Tests if the position (translated to screen transform matrix) hits any node in the map
        /// </summary>
        /// <param name="Point"></param>
        /// <param name="Hit"></param>
        /// <returns></returns>
        bool HitTest(Point Point, out BhavFlowTreeNode Hit)
        {
            PointF transformed = ScreenToVisualSpaceTransform(Point);
            var hits = _visualStateManager.CurrentTree.Values.Where(x => x.Area.Contains(transformed));
            Hit = hits.LastOrDefault();
            return hits.Any();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                if (_visualStateManager.CurrentInputMode == VisualStateManager.VisualInputModes.Idle)
                {
                    if (!HitTest(e.Location, out BhavFlowTreeNode HitTestNode))
                        _visualStateManager.CurrentInputMode = VisualStateManager.VisualInputModes.Panning;
                    else
                    { // Node has been selected
                        var mouseTrans = ScreenToVisualSpaceTransform(e.Location);                        
                        _visualStateManager.OnDragStart(HitTestNode, mouseTrans, e.Location);                        
                    }
                }
                _visualStateManager.LastMousePos = e.Location;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            _visualStateManager.OnMouseMove(e, out bool redraw);
            if (redraw)
                this.Invalidate();
        }
static bool easterEgg = false;
        protected override void OnMouseUp(MouseEventArgs e)
        {
            void SaySorry()
            {
                MessageBox.Show($"This feature {(easterEgg ? "still" : "")} isn't ready yet.", $"{(easterEgg ? "Please be aware" : "Sorry!")}");
                easterEgg = true;
            }

            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left)
            {
                if (_visualStateManager.CurrentInputMode == VisualStateManager.VisualInputModes.Dragging)
                {
                    //**RESET DRAGGING PARAMS
                    _visualStateManager.CurrentInputMode = VisualStateManager.VisualInputModes.Idle;

                    if (Math.Abs(_visualStateManager.DragEnterPos.X - _visualStateManager.LastMousePos.X) < 5 && Math.Abs(_visualStateManager.DragEnterPos.Y - _visualStateManager.LastMousePos.Y) < 5)
                    { // Click due to not leaving the established radius around the mouse cursor when MouseDown                        
                        var mouseTrans = ScreenToVisualSpaceTransform(e.Location);
                        PointF localPos = new PointF(mouseTrans.X - _visualStateManager.DraggingInstance.Position.X, mouseTrans.Y - _visualStateManager.DraggingInstance.Position.Y);
                        if (localPos.Y < 0 || localPos.X < 0)
                            return;
                        ClickNode(_visualStateManager.DraggingInstance, localPos);
                    }
                    else
                    { // Confirm drag action
                        bool isFalseConnector = false;
                        switch (_visualStateManager.DraggingAction)
                        {
                            case VisualStateManager.DraggingActions.DraggingFalseConnector:
                                isFalseConnector = true;
                                goto case VisualStateManager.DraggingActions.DraggingTrueConnector;
                            case VisualStateManager.DraggingActions.DraggingTrueConnector:
                                //CONFIRM THIS IS A PRIM
                                if (_visualStateManager.DraggingInstance.Type != TREENodeEntry.TREEBoxType.Primitive)
                                {
                                    SaySorry();
                                    break;
                                }

                                //CONFIRM CONNECTOR DRAG COMPLETION
                                if (_visualStateManager.DraggingInstance.InstructionIndex < (ushort)BHAVTerminators.Error)
                                {
                                    //this CANNOT be done to termination nodes, they have no further connections

                                    //Find which Node the user is dragging onto
                                    HitTest(e.Location, out BhavFlowTreeNode HitTestNode);
                                    ushort TargetInst = 0;
                                    if (HitTestNode != null)
                                    {
                                        switch (HitTestNode.Type)
                                        {
                                            case TREENodeEntry.TREEBoxType.Primitive:
                                                TargetInst = HitTestNode.InstructionIndex;
                                                break;
                                            case TREENodeEntry.TREEBoxType.True:
                                                TargetInst = (ushort)BHAVTerminators.True;
                                                break;
                                            case TREENodeEntry.TREEBoxType.False:
                                                TargetInst = (ushort)BHAVTerminators.False;
                                                break;
                                            default:
                                                TargetInst = 0;
                                                break;
                                        }
                                    }
                                    if (TargetInst == 0)
                                    {
                                        //Fix for lines that stay randomly on the canvas
                                        Invalidate();
                                        return;
                                    }

                                    //Set connection
                                    if (isFalseConnector)
                                        CurrentBehavior[_visualStateManager.DraggingInstance.InstructionIndex].Target2 = TargetInst;
                                    else
                                        CurrentBehavior[_visualStateManager.DraggingInstance.InstructionIndex].Target1 = TargetInst;

                                    UpdateGUI(CurrentBehavior);
                                    if (TargetInst < (ushort)BHAVTerminators.Error)
                                        SelectViaInstructionScriptIndex(TargetInst);
                                }
                                break;
                            case VisualStateManager.DraggingActions.DraggingNode:
                                _visualStateManager.SetTREEDetail(_visualStateManager.DraggingInstance.NodeID, _visualStateManager.DraggingInstance.Position);
                                break;
                        }
                    }
                }
                _visualStateManager.CurrentInputMode = VisualStateManager.VisualInputModes.Idle;
                _visualStateManager.DraggingAction = VisualStateManager.DraggingActions.None;

                Invalidate();
            }
        }

        void SelectViaInstructionScriptIndex(int InstructionScriptIndex)
        {
            if (InstructionScriptIndex < 0)
            {
            
                _selectedIndex = -1;
                selectedNode = null;
                SelectedInstChanged?.Invoke(this, new EventArgs());
                return;
            }

            //look through the tree data for the requested node
            if (!_visualStateManager.CurrentTree.TryGetValue((ushort)InstructionScriptIndex, out selectedNode))
            { // failed to locate node requested
                InstructionScriptIndex = -1;
                selectedNode = null;
            }
            _selectedIndex = InstructionScriptIndex;
            SelectedInstChanged?.Invoke(this, new EventArgs());
        }

        void ClickNode(BhavFlowTreeNode Clicked, PointF LocalPosition)
        {
            bool DoFollow(bool IsTrueConnection)
            {
                //get the connection
                var connection = GetNextPrimitiveConnection(Clicked, IsTrueConnection);
                if (connection != null)
                {
                    SelectViaInstructionScriptIndex(connection.InstructionIndex);
                    return true;
                }
                return false;
            }
            void DoComment() => CommentDialog(Clicked.NodeID);

            switch (Clicked.Type)
            {
                default:
                    //everything else just has comment action available
                    DoComment();
                    break;
                case TREENodeEntry.TREEBoxType.Goto:
                case TREENodeEntry.TREEBoxType.Label:
                case TREENodeEntry.TREEBoxType.Primitive:
                    //set up click regions
                    bool trueEnabled = true;
                    bool falseEnabled = Clicked.Type == TREENodeEntry.TREEBoxType.Primitive;
                    bool commentEnabled = true;

                    // Primitives get special logic
                    BhavInstNode.NodeAreas nodeClickRegion = BhavInstNode.GetNodeClickRegion(Clicked.Area, LocalPosition, trueEnabled, falseEnabled, commentEnabled);
                    if (Clicked.NodeID >= (ushort)BHAVTerminators.Error)//control nodes are too small for this logic
                        nodeClickRegion = BhavInstNode.NodeAreas.Body;

                    switch (nodeClickRegion)
                    {
                        case BhavInstNode.NodeAreas.Body:
                            SelectNode(Clicked);
                            break;
                        case BhavInstNode.NodeAreas.True:
                            DoFollow(true); // follow to true node
                            break;
                        case BhavInstNode.NodeAreas.False:
                            DoFollow(false); // follow to false node
                            break;
                        case BhavInstNode.NodeAreas.Comment:
                            DoComment();
                            break;
                    }
                    break;
            }
        }      
        
        private void CommentDialog(ushort NodeID)
        {
            string initialCommentText = "";
            if (_visualStateManager.CurrentTree.TryGetValue(NodeID, out var persistentData))
                initialCommentText = persistentData.Comment;
            CommentDialog dlg = new CommentDialog(initialCommentText)
            {
                Owner = Application.OpenForms.Cast<Form>().FirstOrDefault()
            };
            dlg.ShowDialog();
            if (dlg.DialogResult == DialogResult.OK)
            {
                _visualStateManager.SetTREEDetail(NodeID, dlg.UserComment);
                Invalidate();
            }
        }

        private static PointF FindWidestLayerBetweenLayers(int StartLayer, int EndLayer, Dictionary<int, TreeNodeLayerInfo> LayerMap)
        {
            PointF Widest = new PointF(0, 0);
            for(int layer = StartLayer; layer > 0; layer--)
            {
                if (layer == EndLayer) break;
                var layerInfo = LayerMap[layer];                
                if (Widest.X < layerInfo.PixelWidth)
                {
                    Widest.X = layerInfo.PixelWidth;
                    Widest.Y = layerInfo.LayerY;
                }                
            }
            return Widest;
        }
        private static int FindLayerByY(int Y, Dictionary<int, TreeNodeLayerInfo> LayerMap)
        {
            for (int layer = 0; layer < LayerMap.Count; layer++)
            {
                var layerInfo = LayerMap[layer];
                if (layerInfo.LayerY < Y)
                    continue;
                else return layer;
            }
            return -1;
        }

        /// <summary>
        /// If a node points to an <see cref="Instruction"/> that is not supplied by the <see cref="CurrentBehavior"/>, this happens.
        /// </summary>
        static void HandleNULLReference(Bhav Script, BhavInstructionInfo InstructionIndex, BhavInstructionInfo ReferencedBy)
        {
#if DEBUG
            MessageBox.Show($"In the BHAV: {Script.ResourceName} the instruction {ReferencedBy?.ScriptInstructionIndex.ToString() ?? "null"} " +
                $"references instruction: {InstructionIndex}, which is not present in this file.");
#endif
            return;
            if (ReferencedBy != null)
            {
                Instruction i = Script[ReferencedBy.ScriptInstructionIndex];
                if (i.Target1 == InstructionIndex.ScriptInstructionIndex) 
                    i.Target1 = (ushort)BHAVTerminators.Error;
                else if (i.Target2 == InstructionIndex.ScriptInstructionIndex)
                    i.Target2 = (ushort)BHAVTerminators.Error;
            }
        }

        private static Dictionary<int, TreeNodeLayerInfo> AssembleNodeLayers(Bhav Script)
        {
            //Key is BhavIndex, Value is DrawIndex
            Dictionary<int, TreeNodeLayerInfo> instructionLayers = new Dictionary<int, TreeNodeLayerInfo>()
            {
                { 0, new TreeNodeLayerInfo(0)}
            };
            HashSet<ushort> reservedScriptInstances = new HashSet<ushort>(); 

            void AddNode(int Layer, ushort Index, BhavInstructionInfo Referencer)
            {
                if (reservedScriptInstances.Contains(Index))
                    return; // already processed                

                var newInst = new BhavInstructionInfo(Index);

                //check for null reference before adding
                if (Index < (ushort)BHAVTerminators.Error)
                {
                    //** check for null references
                    if (!newInst.TryGetInstruction(Script, out _))
                    {
                        HandleNULLReference(Script, newInst, Referencer);
                        return; // is null, leave
                    }
                }

                // add to layer
                if (!instructionLayers.ContainsKey(Layer))
                    instructionLayers.Add(Layer, new TreeNodeLayerInfo(Layer, newInst));
                else
                    instructionLayers[Layer].Instructions.Add(newInst);
                reservedScriptInstances.Add(Index); // reserve this instruction

                //ensure this isnt a terminator
                if (Index < (ushort)BHAVTerminators.Error)
                {
                    //true
                    AddNode(Layer + 1, Script[Index].Target1, newInst);
                    //false
                    AddNode(Layer + 1, Script[Index].Target2, newInst);
                }
                else
                { // terminator
                    ;
                }
            }

            AddNode(0,0,null);

            //BHAV TERMINATORS CHECKLIST ALL MUST BE IN THE DOCUMENT
            if (!reservedScriptInstances.Contains((ushort)BHAVTerminators.True))
                instructionLayers[instructionLayers.Keys.Last()].Instructions.Add(new BhavInstructionInfo((ushort)BHAVTerminators.True));
            if (!reservedScriptInstances.Contains((ushort)BHAVTerminators.False))
                instructionLayers[instructionLayers.Keys.Last()].Instructions.Add(new BhavInstructionInfo((ushort)BHAVTerminators.False));
            if (!reservedScriptInstances.Contains((ushort)BHAVTerminators.Error))
                instructionLayers[instructionLayers.Keys.Last()].Instructions.Add(new BhavInstructionInfo((ushort)BHAVTerminators.Error));

            return instructionLayers;
        }

        /// <summary>
        /// Calculates the node map and generates the complete visual tree.
        /// <para/>This can use persistent data from the <see cref="VisualStateManager.CurrentTree"/> property to prevent unwanted moving of nodes between calls
        /// </summary>
        /// <exception cref="IndexOutOfRangeException"></exception>
        private void BuildNodeMap()
        {
            if (!_visualStateManager.UserTreeSet)
                throw new InvalidOperationException("There is no TREE created for this document. This should have been caught much earlier than BuildNodeMap()!");

            int yMargin = _visualStateManager.DocumentTreeFlowItemYPadding;
            int xMargin = _visualStateManager.DocumentTreeFlowItemXPadding;

            int DocumentXMiddle = _visualStateManager.DocumentXCenter;

            if (!CurrentBehavior.Any()) return;

            Dictionary<int, TreeNodeLayerInfo> layers = _context.LayerMap = AssembleNodeLayers(CurrentBehavior);
            HashSet<int> checkedIndices = new HashSet<int>();

            //DO CONNECTED NODES FIRST
            for(int layer = 0; layer < layers.Count; layer++)
            {
                //foreach layer, add all nodes next to one another in order
                int y = (yMargin + BhavFlowTreeNode.DefaultNodeHeight) * layer;
                int layerX = DocumentXMiddle; // start in the middle

                //get the layer info
                TreeNodeLayerInfo layerInfo = layers[layer];
                List<BhavInstructionInfo> instSet = layerInfo.Instructions; // instructions by script index

                //measure the width of the layer for use in drawing looping lines
                layerInfo.Measure(xMargin);
                int layerWidth = layerInfo.PixelWidth;
                layerInfo.LayerY = y;

                for (int nodeIndexInLayer = 0; nodeIndexInLayer < instSet.Count; nodeIndexInLayer++)
                {
                    BhavInstructionInfo instInfo = instSet[nodeIndexInLayer];
                    checkedIndices.Add(instInfo.ScriptInstructionIndex);

                    //generate an X position in the layer creating a neat cohesive flow
                    int x = (layerX - (layerWidth / 2)) + (nodeIndexInLayer * (BhavFlowTreeNode.DefaultNodeWidth + xMargin)) - (BhavFlowTreeNode.DefaultNodeWidth / 2);

                    // attempt to get serialized visual state info (e.g. position on the node map, etc.) from the TREE instance
                    if (_visualStateManager.CurrentTree.TryGetValue(instInfo.ScriptInstructionIndex, out BhavFlowTreeNode nodeInfo) && nodeInfo.HasUserPosition)
                    {
                        x = nodeInfo.X;
                        y = nodeInfo.Y;
                    }
                    else
                    {
                        _visualStateManager.SetTREEDetail(instInfo.ScriptInstructionIndex, new PointF(x, y));
                        _visualStateManager.SetTREEDetail(instInfo.ScriptInstructionIndex, new SizeF(BhavFlowTreeNode.DefaultNodeWidth, BhavFlowTreeNode.DefaultNodeHeight));
                        nodeInfo = _visualStateManager.CurrentTree[(ushort)instInfo.ScriptInstructionIndex];
                    }
                    nodeInfo.HighlightMode = BhavFlowTreeNode.HighlightReasons.None;
                }
            }
            //**

            //**SCAN FOR UNLINKED ENTRIES
            if (checkedIndices.Count != CurrentBehavior.Count)
            { // unlinked entries
                int x = DocumentXMiddle + 100;
                int layer = 0;
                for(ushort index = 0; index < CurrentBehavior.Count; index++)
                {
                    int y = (yMargin + BhavFlowTreeNode.DefaultNodeHeight) * layer;
                    if (!checkedIndices.Contains(index))
                    {
                        var info = new BhavInstructionInfo(index);
                        if (!layers.ContainsKey(layer))
                            layers.Add(layer, new TreeNodeLayerInfo(layer));
                        layers[layer].Instructions.Add(info);

                        // attempt to get serialized visual state info (e.g. position on the node map, etc.) from the TREE instance
                        if (_visualStateManager.CurrentTree.TryGetValue(info.ScriptInstructionIndex, out BhavFlowTreeNode unlinkedNode) && unlinkedNode.HasUserPosition)
                        {
                            x = unlinkedNode.X;
                            y = unlinkedNode.Y;
                        }
                        else // update position in TREE
                        {
                            _visualStateManager.SetTREEDetail(info.ScriptInstructionIndex, new PointF(x, y));
                            _visualStateManager.SetTREEDetail(info.ScriptInstructionIndex, new SizeF(BhavFlowTreeNode.DefaultNodeWidth, BhavFlowTreeNode.DefaultNodeHeight));
                            unlinkedNode = _visualStateManager.CurrentTree[info.ScriptInstructionIndex];
                        }

                        unlinkedNode.HighlightMode = BhavFlowTreeNode.HighlightReasons.Unlinked;
                        layer++;
                        checkedIndices.Add(index);                        
                    }
                }
            }
            //**

            //SET THEME and final corrections
            Color[] theme =
            {
                Color.FromArgb(255,191, 205, 219), // PRIM                
                Color.Green, //True = 1,
                Color.Red, //False = 2,
                Color.DarkGreen, //Comment = 3,
                Color.Blue, //Label = 4,
                Color.Gray, //Goto = 5 //no comment size, roughly primitive sized (180, 48), pointer goes to Label
            };
            Color[] theme_foreground =
            {
                Color.Black, // PRIM                
                Color.White, //True = 1,
                Color.White, //False = 2,
                Color.White, //Comment = 3,
                Color.White, //Label = 4,
                Color.White, //Goto = 5 //no comment size, roughly primitive sized (180, 48), pointer goes to Label
            };

            foreach (var nodeInfo in _visualStateManager.CurrentTree)
            {
                var node = nodeInfo.Value;
                if (nodeInfo.Key != node.NodeID)
                    node.NodeID = nodeInfo.Key;
                if (node.Type == TREENodeEntry.TREEBoxType.Primitive)
                {
                    if (node.NodeID < (ushort)BHAVTerminators.Error)
                    {
                        if (node.Height < (BhavFlowTreeNode.DefaultNodeHeight * .80))
                            node.Height = (ushort)(BhavFlowTreeNode.DefaultNodeHeight * .80);
                    }
                    else node.Height = 25;
                }
                node.BackColor = theme[(int)node.Type];
                node.ForeColor = theme_foreground[(int)node.Type];
            }
        }        

        protected override void OnPaint(PaintEventArgs e)
        {
            void DrawDraggingLine(PointF OriginPoint, Color LineColor, int Thickness = 3, int ArrowSize = 3)
            {
                using (Pen connector = new Pen(LineColor, Thickness))
                {
                    connector.CustomEndCap = new AdjustableArrowCap(ArrowSize, ArrowSize, true);
                    e.Graphics.DrawLine(connector, OriginPoint, _visualStateManager.CalculatedDraggingNewPosition);
                }
            }
            bool DrawConnectorBase(RectangleF SourceArea, RectangleF TargetArea, PointF OriginPoint, Color LineColor, int Thickness = 3, int ArrowSize = 3)
            {
                PointF DestinationPoint = new PointF(TargetArea.Location.X + TargetArea.Width / 2, TargetArea.Location.Y);

                bool linearStyle = true;
                PointF p1 = OriginPoint;
                PointF p2, p3; p2 = p3 = new PointF();

                if (OriginPoint.Y > DestinationPoint.Y) // we're looping backward or the line will clip thru other nodes, swing it around the side of the canvas
                {
                    DestinationPoint.Y = TargetArea.Location.Y + TargetArea.Height;
                    //DRAW ARC
                    linearStyle = false;
                    int startLayer = FindLayerByY((int)(SourceArea.Y + SourceArea.Height + 5), LayerMap);
                    int endLayer = FindLayerByY((int)DestinationPoint.Y, LayerMap);
                    if (startLayer < 0 || endLayer < 0)
                        linearStyle = true;
                    else
                    {
                        if (startLayer == endLayer)
                        {// break out, just make a little bend
                            p2 = p3 = new PointF((OriginPoint.X + DestinationPoint.X) / 2f, OriginPoint.Y + 25);
                            goto done;
                        }
                        PointF widest = FindWidestLayerBetweenLayers(startLayer, endLayer, LayerMap);
                        if (widest.X == 0 || widest.Y == 0)
                            linearStyle = true;
                        else
                        {
                            bool isRightSided = (TargetArea.X + (TargetArea.Width / 2)) < (SourceArea.X + (SourceArea.Width / 2));
                            DestinationPoint = new PointF(!isRightSided ? TargetArea.Location.X : TargetArea.Location.X + TargetArea.Width, TargetArea.Location.Y + (TargetArea.Height / 2));

                            float deltaY = Math.Max(DestinationPoint.Y, OriginPoint.Y) - Math.Min(OriginPoint.Y, DestinationPoint.Y);

                            float y1 = Math.Min(OriginPoint.Y, DestinationPoint.Y) + (deltaY / 3f) + (SourceArea.Height / 2f);
                            float y2 = Math.Min(OriginPoint.Y, DestinationPoint.Y) + ((deltaY / 3f) * 2f) + (SourceArea.Height / 2f);

                            if (isRightSided) // right side
                                p2 = p3 = new PointF((SourceArea.X + (widest.X / 2)) + 25, 0);
                            else
                                p2 = p3 = new PointF(SourceArea.X - (25) - (widest.X / 2), 0);
                            p2.Y = y2;
                            p3.Y = y1;
                        }
                    }
                }
            done:
                PointF p4 = DestinationPoint;

                using (Pen connector = new Pen(LineColor, Thickness))
                {
                    connector.CustomEndCap = new AdjustableArrowCap(ArrowSize, ArrowSize, true);
                    if (linearStyle)
                        e.Graphics.DrawLine(connector, p1, p4);
                    else
                        e.Graphics.DrawBezier(connector, p1, p2, p3, p4);
                }

                return true;
            }
            bool DrawConnector(RectangleF SourceArea, BhavFlowTreeNode link, bool IsLeftSided, PointF OriginPoint, Color LineColor, int Thickness = 3, int ArrowSize = 3)
            {
                if (link == null)
                    return false;
                if (link.NodeID >= (ushort)BHAVTerminators.Error) // terminator routine
                {
                    BHAVTerminators type = (BHAVTerminators)link.NodeID;
                    RectangleF area = new RectangleF(IsLeftSided ? SourceArea.X - 75 : (SourceArea.X + (75)),
                        OriginPoint.Y + (_visualStateManager.DocumentTreeFlowItemYPadding / 2) - (25 / 2), 0, 25);
                    ControlNode.DrawRaw(e.Graphics, ref area, Color.White, type);
                    return DrawConnectorBase(SourceArea, area, OriginPoint, LineColor, Thickness, ArrowSize); ;
                }
                return DrawConnectorBase(SourceArea, link.Area, OriginPoint, LineColor, Thickness, ArrowSize);
            }
            void DrawMessage(string Message, Color Color, int X = 200, int Y = 100)
            {
                if (string.IsNullOrEmpty(Message)) return;
                //draw the text on the canvas
                using (Brush fontBrush = new SolidBrush(Color))
                    e.Graphics.DrawString(Message, new Font("Microsoft Sans Serif", 12), fontBrush, new PointF(X, Y));                        
            }
            bool IsInViewableSpace(RectangleF ClippingRegion, RectangleF Boundary) => Boundary.IntersectsWith(ClippingRegion);

            //**function starts**
            base.OnPaint(e);
            int DRAWCALLS = 0;

            try
            {
                // manually draw controls to canvas
                // true node is left, false node is right

                if (_selectedIndex == -1)
                    selectedNode = null;

                //set quality settings
                e.Graphics.SmoothingMode = SmoothingMode.HighQuality;
                e.Graphics.CompositingMode = CompositingMode.SourceOver;
                e.Graphics.CompositingQuality = CompositingQuality.HighQuality;

                //check to ensure the TREE is present
                if (!_visualStateManager.UserTreeSet)
                {
                    DrawMessage($"This document has no TREE set. It cannot be displayed.", Color.Red);
                    return;
                }

                int arrowSize = 3;
                int outlineSize = 5;

                //update matrix transformation
                using (Matrix world = _visualStateManager.GetMatrix())
                    e.Graphics.Transform = world;

                //determine the clipping area where the user can see
                float zoom = 1f;
                RectangleF clippingRegion = new RectangleF(
                    (-_visualStateManager.ScreenPanX) / zoom,
                    (-_visualStateManager.ScreenPanY) / zoom,
                    Width / zoom,
                    Height / zoom);
                e.Graphics.SetClip(clippingRegion);                

                //draw each node in the TREE
                foreach (KeyValuePair<ushort, BhavFlowTreeNode> nodeInfo in _visualStateManager.CurrentTree)
                {
                    RectangleF userArea = nodeInfo.Value.Area;                    

                    BhavInstructionInfo bhavInstruction = new BhavInstructionInfo(nodeInfo.Key);
                    BhavFlowTreeNode runtimeNode = nodeInfo.Value;
                    if (runtimeNode == null)
                        throw new NullReferenceException("Runtime state info for the node is NULL");

                    // draw only if any of the node is in visual space, otherwise only draw lines to it
                    if (IsInViewableSpace(clippingRegion, userArea)) 
                    {
                        // switch rendering technique
                        switch (nodeInfo.Value.Type)
                        {
                            case TREENodeEntry.TREEBoxType.Primitive:
                                {
                                    //control nodes are special
                                    if (bhavInstruction.ScriptInstructionIndex >= (ushort)BHAVTerminators.Error)
                                    {
                                        DRAWCALLS++;
                                        ControlNode.DrawRaw(e.Graphics, ref userArea, runtimeNode == selectedNode ? Color.Orange : Color.White, (BHAVTerminators)bhavInstruction.ScriptInstructionIndex);
                                        continue;
                                    }

                                    //attempt to find the referenced instruction info -- if not found, this is a big problem.
                                    bhavInstruction.TryGetInstruction(CurrentBehavior, out Instruction thisInstruction);
                                    if (thisInstruction == null) // means cant be dereferenced back into an instruction.. happens with control nodes or comments and such
                                        throw new NullReferenceException("Instruction could not be found by index (was it deleted?): " + nodeInfo.Key);

                                    // can we find a control produced for this control yet already?                    
                                    if (!VisualMap.ContainsKey(bhavInstruction))
                                        VisualMap.Add(bhavInstruction, new BhavInstNode());
                                    //set the visual state
                                    BhavInstNode visualComponent = (BhavInstNode)VisualMap[bhavInstruction];
                                    {
                                        string nodeText = ((BhavWiz)thisInstruction).LongName;
                                        if (nodeText.Contains(']'))
                                            nodeText = nodeText.Substring(nodeText.IndexOf(']') + 1); // trim the [prim 0x0000] text as it's not really needed and is shown on the right any way.
                                        visualComponent.NodeTitle = nodeText.Trim();
                                        visualComponent.Width = runtimeNode.Width; // leave more room for the T & F
                                        visualComponent.Height = runtimeNode.Height; // leave more room for the T & F
                                        visualComponent.RightMarginText = runtimeNode.InstructionIndex.ToString("X");
                                        visualComponent.AccentColor = runtimeNode.BackColor;
                                        visualComponent.TextColor = runtimeNode.ForeColor;
                                        visualComponent.NodeTrueEnabled = true;
                                        visualComponent.NodeFalseEnabled = true;
                                    }
                                    //figure out the highlight state
                                    BhavFlowTreeNode.HighlightReasons hilighted = runtimeNode.HighlightMode;
                                    if (nodeInfo.Key == 0)
                                        hilighted = BhavFlowTreeNode.HighlightReasons.Entrypoint; // must always draw the entrypoint node
                                    if (runtimeNode == selectedNode)
                                        hilighted = BhavFlowTreeNode.HighlightReasons.Attention;
                                    if (hilighted != BhavFlowTreeNode.HighlightReasons.None)
                                    { // draw hilite
                                        Color hilightColor = hilighted == BhavFlowTreeNode.HighlightReasons.Entrypoint ? Color.DarkGreen : Color.Orange;
                                        hilightColor = hilighted == BhavFlowTreeNode.HighlightReasons.Unlinked ? Color.Black : hilightColor;
                                        using (Brush outlineBrush = new SolidBrush(hilightColor))
                                            e.Graphics.FillRectangle(outlineBrush, new RectangleF(PointF.Subtract(userArea.Location, new Size(outlineSize, outlineSize)), new SizeF(userArea.Size.Width + (outlineSize * 2), (userArea.Size.Height + (outlineSize * 2)))));
                                    }
                                    //draw it
                                    using (Bitmap render = visualComponent.Render())
                                        e.Graphics.DrawImage(render, userArea.Location);
                                }
                                break;
                            case TREENodeEntry.TREEBoxType.True:
                            case TREENodeEntry.TREEBoxType.False:
                                {
                                    string nodeContent = nodeInfo.Value.Type.ToString().Substring(0, 1);
                                    // instruction node here -- VIRTUAL                    
                                    if (!VisualMap.ContainsKey(bhavInstruction))
                                        VisualMap.Add(bhavInstruction, new BhavInstBlankNode());
                                    BhavInstBlankNode visualComponent = (BhavInstBlankNode)VisualMap[bhavInstruction];
                                    { // set the visual component of the node
                                        visualComponent.NodeTitle = nodeContent;
                                        visualComponent.Width = runtimeNode.Width;
                                        visualComponent.Height = runtimeNode.Height;
                                        visualComponent.AccentColor = runtimeNode.BackColor;
                                        visualComponent.TextColor = runtimeNode.ForeColor;
                                        visualComponent.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
                                    }
                                    using (Bitmap render = visualComponent.Render())
                                        e.Graphics.DrawImage(render, userArea.Location);
                                }
                                break;
                            case TREENodeEntry.TREEBoxType.Goto:
                            case TREENodeEntry.TREEBoxType.Label:
                                {
                                    string nodeContent = $"[{nodeInfo.Key:X}] {nodeInfo.Value.Type}: {nodeInfo.Value.Comment}";
                                    if (nodeInfo.Value.Type == TREENodeEntry.TREEBoxType.Goto)
                                    {
                                        var myLabel = GetOutwardConnection(nodeInfo.Value, true);
                                        if (myLabel != null && myLabel.Type == TREENodeEntry.TREEBoxType.Label)
                                            nodeContent = $"[{nodeInfo.Key:X}] {nodeInfo.Value.Type}: {myLabel.Comment} \n{nodeInfo.Value.Comment}";
                                    }

                                    // instruction node here -- VIRTUAL                       
                                    if (!VisualMap.ContainsKey(bhavInstruction))
                                        VisualMap.Add(bhavInstruction, new BhavInstNode());
                                    BhavInstNode visualComponent = (BhavInstNode)VisualMap[bhavInstruction];
                                    { // set the visual component of the node
                                        visualComponent.NodeTitle = nodeContent;
                                        visualComponent.Width = runtimeNode.Width; // leave more room for the T & F
                                        visualComponent.Height = runtimeNode.Height; // leave more room for the T & F
                                        visualComponent.AccentColor = runtimeNode.BackColor;
                                        visualComponent.TextColor = runtimeNode.ForeColor;
                                        visualComponent.RightMarginText = nodeInfo.Key.ToString("X");
                                        visualComponent.NodeTrueEnabled = true;
                                        visualComponent.NodeFalseEnabled = false;
                                    }
                                    using (Bitmap render = visualComponent.Render())
                                        e.Graphics.DrawImage(render, userArea.Location);
                                }
                                break;
                            case TREENodeEntry.TREEBoxType.Comment:
                                {
                                    string commentContent = $"[{nodeInfo.Key:X}]" + (string.IsNullOrWhiteSpace(nodeInfo.Value.Comment) ? nodeInfo.Value.Type.ToString() : nodeInfo.Value.Comment);
                                    // instruction node here -- VIRTUAL                       
                                    if (!VisualMap.ContainsKey(bhavInstruction))
                                        VisualMap.Add(bhavInstruction, new BhavInstBlankNode());
                                    IBhavRenderable visualComponent = VisualMap[bhavInstruction];
                                    { // set the visual component of the node
                                        visualComponent.NodeTitle = commentContent;
                                        visualComponent.Width = runtimeNode.Width;
                                        visualComponent.Height = runtimeNode.Height;
                                        visualComponent.AccentColor = runtimeNode.BackColor;
                                        visualComponent.TextColor = runtimeNode.ForeColor;
                                    }
                                    using (Bitmap render = visualComponent.Render())
                                        e.Graphics.DrawImage(render, userArea.Location);
                                }
                                break;
                        }

                        //draw user comments if visible
                        switch (nodeInfo.Value.Type)
                        {
                            default: break;
                            case TREENodeEntry.TREEBoxType.False:
                            case TREENodeEntry.TREEBoxType.True:
                            case TREENodeEntry.TREEBoxType.Primitive:
                            //case TREENodeEntry.TREEBoxType.Label:
                            case TREENodeEntry.TREEBoxType.Goto:
                                string rawComment = nodeInfo.Value.Comment ?? string.Empty;
                                const int chunkSize = 75;
                                string lineBreak = Environment.NewLine;

                                var sb = new StringBuilder(rawComment.Length + (rawComment.Length / chunkSize) * lineBreak.Length);
                                for (int i = 0; i < rawComment.Length; i += chunkSize)
                                {
                                    if (i > 0)
                                    {
                                        sb.Append(lineBreak);
                                    }

                                    int length = Math.Min(chunkSize, rawComment.Length - i);
                                    sb.Append(rawComment, i, length);
                                }
                                string cleanedComment = sb.ToString();

                                //draw the text on the node
                                using (Brush fontBrush = new SolidBrush(Color.DarkBlue))
                                    e.Graphics.DrawString(cleanedComment, new Font("Microsoft Sans Serif", 10), fontBrush, userArea.Location + new Size((int)(userArea.Width) + 10, 0));
                                break;
                        }

                        DRAWCALLS++;
                    }

                    //draw arrows from this node to any other nodes regardless of if it's visible or not
                    switch (nodeInfo.Value.Type)
                    {
                        default: break;
                        case TREENodeEntry.TREEBoxType.Primitive:
                        case TREENodeEntry.TREEBoxType.Label:
                        case TREENodeEntry.TREEBoxType.Goto:
                            int Thickness = 4;

                            //this is the dock position of the bottom of THIS NODE
                            PointF BotDock = new PointF(userArea.Location.X + userArea.Width / 4, (userArea.Location.Y + userArea.Height) - 5);

                            //TRUE
                            if (runtimeNode == _visualStateManager.DraggingInstance && _visualStateManager.DraggingAction == VisualStateManager.DraggingActions.DraggingTrueConnector)
                                DrawDraggingLine(BotDock, Color.Green, Thickness, arrowSize); // USER DRAGGING
                            else
                            { // Normal Draw Routine                                
                                DrawConnector(runtimeNode.Area, GetOutwardConnection(runtimeNode, true), true, BotDock, Color.Green, Thickness, arrowSize);
                            }

                            //Primitives can return false, nothing else can do this.
                            if (nodeInfo.Value.Type != TREENodeEntry.TREEBoxType.Primitive)
                                break;

                            //FALSE
                            BotDock = new PointF((userArea.Location.X + (userArea.Width / 4) * 3), (userArea.Location.Y + userArea.Height) - 5);
                            if (runtimeNode == _visualStateManager.DraggingInstance && _visualStateManager.DraggingAction == VisualStateManager.DraggingActions.DraggingFalseConnector)
                                DrawDraggingLine(BotDock, Color.Red, Thickness, arrowSize); // user dragging
                            else
                            { // Normal draw routine
                                DrawConnector(userArea, GetOutwardConnection(runtimeNode, false), false, BotDock, Color.Red, Thickness, arrowSize);
                            }
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                DrawMessage($"A rendering error has occured: {ex}", Color.Red);                
            }
            finally
            {
#if DEBUG
                DrawMessage("[debug] Draw Calls: " + DRAWCALLS, Color.Blue, (int)(-_visualStateManager.ScreenPanX + 10), (int)(-_visualStateManager.ScreenPanY + 50));
#endif
                // yeah oops don't dispose graphics lol :{
            }
        }

        public void Sort()
        {
            int index = SelectedIndex;
            SelectedIndex = -1;

            this.Parent.Cursor = Cursors.WaitCursor;
            CurrentBehavior.Sort();
            this.Parent.Cursor = Cursors.Default;

            _visualStateManager.CurrentTree.ClearAllNodePositions();
            
            UpdateGUI(CurrentBehavior);
            SelectViaInstructionScriptIndex(index);
        }

        public void MoveInst(int Index)
        {
            return; // no need.
        }

        public void Add(BhavUIAddType Type)
        {
            if (_selectedIndex >= CurrentBehavior.Count) throw new Exception("Internal failure: csel out of range");

            PointF createPosition = new PointF();
            if (selectedNode != null)
                createPosition = selectedNode.Position + new SizeF(selectedNode.Width + 30, 0);

            Instruction i = (_selectedIndex >= 0) ? CurrentBehavior[_selectedIndex].Clone() : new Instruction(CurrentBehavior);
            int newLine = (Type == BhavUIAddType.Default) ? CurrentBehavior.Count : _selectedIndex + 1;

            try
            {
                CurrentBehavior.Add(i);

                int index = CurrentBehavior.Count - 1;
                newLine = index; // always add to end it shuffles the TREE order
                //if (index != newLine)
                  //  CurrentBehavior.Move(index, newLine);
                if (_selectedIndex >= 0)
                    switch (Type)
                    {
                        case BhavUIAddType.Default: break;
                        case BhavUIAddType.Unlinked: break;
                        case BhavUIAddType.ViaTrue: ((Instruction)CurrentBehavior[_selectedIndex]).Target1 = (ushort)newLine; break;
                        case BhavUIAddType.ViaFalse: ((Instruction)CurrentBehavior[_selectedIndex]).Target2 = (ushort)newLine; break;
                    }
            }
            catch
            {
                MessageBox.Show(
                    Localization.GetString("toomanylines")
                    , "PJSE: Visual Tree Editor"
                    , MessageBoxButtons.OK, MessageBoxIcon.Error);
                newLine = _selectedIndex;
            }
                        
            UpdateGUI(CurrentBehavior);

            _visualStateManager.SetTREEDetail((ushort)newLine, createPosition);            

            SelectViaInstructionScriptIndex(newLine);
        }
        /// <summary>
        /// Deletes the <see cref="SelectedIndex"/> <see cref="Instruction"/>, using the last node selected. See: <see cref="SelectNode(BhavFlowTreeNode)"/>
        /// </summary>
        /// <param name="Type"></param>
        /// <exception cref="Exception"></exception>
        public void Delete(BhavUIDeleteType Type)
        {
            if (_selectedIndex < 0) throw new Exception("No current instruction");
            if (_selectedIndex >= CurrentBehavior.Count) throw new Exception("Internal failure: csel out of range");

            int removeIndex = _selectedIndex;

            if (Type == BhavUIDeleteType.Pescado && removeIndex < CurrentBehavior.Count - 1)
            {
                foreach (Instruction i in CurrentBehavior)
                {
                    ushort t = (ushort)(removeIndex + 1);
                    if (i.Target1 == removeIndex) i.Target1 = t;
                    if (i.Target2 == removeIndex) i.Target2 = t;
                }
            }

            CurrentBehavior.RemoveAt(removeIndex);

            //move and shift all future tree nodes down once
            var dict = _visualStateManager.CurrentTree;
            if (!dict.Remove((ushort)removeIndex))
            {
                throw new InvalidOperationException($"Node {removeIndex} was not found.");
            }

            var keysToShift = dict.Keys
                .Where(k => k > removeIndex && k < (ushort)BHAVTerminators.Error)
                .OrderBy(k => k)
                .ToList();

            foreach (var key in keysToShift)
            {
                dict[(ushort)(key - 1)] = dict[key];
                dict.Remove(key);
            }

            UpdateGUI(CurrentBehavior);
            SelectViaInstructionScriptIndex(-1);            
        }

        public void Relink()
        {
            ;
        }

        /// <summary>
        /// Adds a <see cref="FileTable.Entry"/> <paramref name="item"/> as long as it is a wrapper for a <see cref="Bhav"/> script, otherwise <see cref="NullReferenceException"/>
        /// </summary>
        /// <param name="item"></param>
        public void Append(FileTable.Entry item)
        {
            if (item == null || !(item.Wrapper is Bhav))
                throw new NullReferenceException(nameof(item));

            Bhav b = (Bhav)item.Wrapper;
            if (b == null) throw new NullReferenceException(nameof(b));

            this.Parent.Cursor = Cursors.WaitCursor;
            ushort offset = (ushort)CurrentBehavior.Count;
            try
            {                
                foreach (Instruction bi in b)
                {
                    try
                    {
                        CurrentBehavior.Add(bi);
                        int i = CurrentBehavior.Count - 1;
                        if (CurrentBehavior[i].Target1 < 0xFFFC)
                            CurrentBehavior[i].Target1 += offset;
                        if (CurrentBehavior[i].Target2 < 0xFFFC)
                            CurrentBehavior[i].Target2 += offset;
                    }
                    catch { break; }
                }
            }
            finally
            {
                this.Parent.Cursor = Cursors.Default;
            }

            UpdateGUI(CurrentBehavior);

            SelectViaInstructionScriptIndex(offset);
        }

        public void DeleteUnlinked()
        {
            ;
        }
    }
}
