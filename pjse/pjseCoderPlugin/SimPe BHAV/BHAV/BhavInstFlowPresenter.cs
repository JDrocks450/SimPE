// **************************************
// * Plugin Made by Bisquick (Bloaty)   *
// * OG plugin is PJSE                  *
// * Pls don't steal & take credit 4 it *
// * Pls don't train ur AI with it <3   *
// * Nov. 20th, 2026                    *
// **************************************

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

namespace pjse.BHAV
{
    public enum BHAVTerminators : ushort
    {
        Exception = 0xFFFC,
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
        private class RuntimeTreeNode
        {
            public enum Styles
            {
                Primitive,
                Control
            }

            public const int DefaultNodeWidth = 200;
            public const int DefaultNodeHeight = 75;


            public Styles Style { get; set; } = Styles.Primitive;

            public PointF Position { get; set; }
            public ushort InstructionIndex { get; }
            public float Width => Size.Width;
            public float Height => Size.Height;
            public SizeF Size { get; set; }
            public RectangleF Area => new RectangleF(Position,Size);
            public string[] Captions { get; set; }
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

            public RuntimeTreeNode(PointF Position, SizeF Size, ushort InstructionIndex, Color BackColor, params string[] Captions)
            {
                this.Position = Position;
                this.InstructionIndex = InstructionIndex;
                this.BackColor = BackColor;
                this.Captions = Captions;
                this.Size = Size;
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
                return PixelWidth = Instructions.Count * (RuntimeTreeNode.DefaultNodeWidth + xMargin);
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
            internal RuntimeTreeNode DraggingInstance { get; set; } = null;
            internal DraggingActions DraggingAction { get; set; }
            internal PointF DragEnterPos;
            internal PointF LastMousePos;
            internal PointF CalculatedDraggingNewPosition { get; set; }
            internal float ScreenPanX { get; private set; } = 0;
            internal float ScreenPanY { get; private set; } = 0;
            internal int DocumentYMargin = 100;
            internal int DocumentXMargin = 100;

            internal TREE CurrentTree { get; private set; } = new TREE();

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

            internal void SetTREE(TREE NodePositionMap) => CurrentTree = NodePositionMap;

            internal void OnReload()
            {
                if (CurrentState == PresenterStates.StartingUp)
                { // Startup Behavior
                    ScreenPanX = STARTUP_SCRPOS_X;
                    ScreenPanY = STARTUP_SCRPOS_Y;
                    CurrentState = PresenterStates.Ready;                    
                }
            }

            internal void OnDragStart(RuntimeTreeNode SelectedNode, PointF MouseWorldPos, PointF MouseScreenPos, BhavInstNode.NodeAreas OverrideDragArea = BhavInstNode.NodeAreas.None)
            {
                PointF localPos = new PointF(MouseWorldPos.X - SelectedNode.Position.X, MouseWorldPos.Y - SelectedNode.Position.Y);
                if (localPos.Y < 0 || localPos.X < 0)
                    return; // ??? this should never happen

                BhavInstNode.NodeAreas nodeClickRegion = OverrideDragArea;
                if (nodeClickRegion == BhavInstNode.NodeAreas.None)
                    nodeClickRegion = BhavInstNode.GetNodeClickRegion(SelectedNode.Area, localPos);

                CurrentInputMode = VisualInputModes.Dragging;
                DraggingInstance = SelectedNode;
                switch (nodeClickRegion)
                {
                    case BhavInstNode.NodeAreas.Body:
                        DraggingAction = DraggingActions.DraggingNode;
                        CalculatedDraggingNewPosition = SelectedNode.Position;
                        break;
                    case BhavInstNode.NodeAreas.True:
                        DraggingAction = DraggingActions.DraggingTrueConnector;
                        CalculatedDraggingNewPosition = MouseWorldPos;
                        break;
                    case BhavInstNode.NodeAreas.False:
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
                            DraggingInstance.Position = CalculatedDraggingNewPosition;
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
                    CurrentTree.Add(ID, new TREE.TREENodeEntry());
                CurrentTree[ID].X = (ushort)Position.X;
                CurrentTree[ID].Y = (ushort)Position.Y;
                CurrentTree[ID].HasUserPosition = true;
            }
            /// <summary>
            /// Sets the position of the <paramref name="MovedNode"/> in the <see cref="CurrentTree"/>
            /// </summary>
            /// <param name="MovedNode"></param>
            internal void SetTREEDetail(ushort ID, string Comment)
            {
                if (!CurrentTree.ContainsKey(ID))
                    CurrentTree.Add(ID, new TREE.TREENodeEntry());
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
            public Dictionary<BhavInstructionInfo, RuntimeTreeNode> NodeMap { get; set; } = new Dictionary<BhavInstructionInfo, RuntimeTreeNode>();
            public Dictionary<BhavInstructionInfo, BhavInstNode> VisualMap { get; set; } = new Dictionary<BhavInstructionInfo, BhavInstNode>();
        }

        public Bhav CurrentBehavior { get; private set; }        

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
        private Dictionary<BhavInstructionInfo, RuntimeTreeNode> NodeMap => _context.NodeMap;
        private Dictionary<BhavInstructionInfo, BhavInstNode> VisualMap => _context.VisualMap;

        public BhavInstFlowPresenter()
        {
            this.DoubleBuffered = true;
            InitializeComponent();

            SelectedInstChanged += NodeSelectionChanged;
            _visualStateManager.OnCameraMoved += OnCameraMoved;

            TREE tree = new TREE();
            using (FileStream fs = File.OpenRead(@"C:\Users\xXJDr\OneDrive\Desktop\54524545 - Edith Flowchart Trees\54524545-00000000-FFFFFFFF-00001003.simpe"))
                tree.Read(fs);
            _visualStateManager.SetTREE(tree);
            _visualStateManager.CurrentTree.SetAllNodePositions(true);
        }

        private void OnCameraMoved(object sender, EventArgs e) => Invalidate();

        private void NodeSelectionChanged(object sender, EventArgs e) => PanToNode(selectedNode);

        public void UpdateGUI(Bhav BehaviorScript)
        {
            _context = new VisualTreeRuntimeContext();

            CurrentBehavior = BehaviorScript;
            BuildNodeMap();

            _visualStateManager.OnReload();
            if (BehaviorScript.Count > 0)
                SelectViaInstructionScriptIndex(0);
            else CreateCameraTransition(new PointF(0, 0));
            Invalidate();              
        }

        //** user input code        

        public event EventHandler SelectedInstChanged;
        private VisualStateManager _visualStateManager { get; } = new VisualStateManager();
        private RuntimeTreeNode selectedNode;

        //***

        private void SelectNode(RuntimeTreeNode FocusNode)
        {
            SelectViaInstructionScriptIndex(FocusNode.InstructionIndex);            
        }

        private void PanToNode(RuntimeTreeNode FocusNode)
        {
            if (FocusNode == null) return;
            PointF focusPos = new PointF(FocusNode.Position.X + (FocusNode.Width / 2), (FocusNode.Position.Y + (FocusNode.Height / 2)));
            PanToPosition(focusPos);
        }

        private void PanToPosition(PointF Position)
        {
            PointF focusPos = new PointF(-Position.X + (this.Width / 2), -Position.Y + (this.Height / 2));
            CreateCameraTransition(focusPos);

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
        bool HitTest(Point Point, out RuntimeTreeNode Hit)
        {
            PointF transformed = ScreenToVisualSpaceTransform(Point);
            var hits = NodeMap.Values.Where(x => x.Area.Contains(transformed));
            Hit = hits.FirstOrDefault();
            return hits.Any();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                if (_visualStateManager.CurrentInputMode == VisualStateManager.VisualInputModes.Idle)
                {
                    if (!HitTest(e.Location, out RuntimeTreeNode HitTestNode))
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

        protected override void OnMouseUp(MouseEventArgs e)
        {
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
                                //CONFIRM CONNECTOR DRAG COMPLETION
                                if (_visualStateManager.DraggingInstance.InstructionIndex < (ushort)BHAVTerminators.Exception)
                                {
                                    //this CANNOT be done to termination nodes, they have no further connections

                                    //Find which Node the user is dragging onto
                                    HitTest(e.Location, out RuntimeTreeNode HitTestNode);
                                    ushort TargetInst = (ushort)BHAVTerminators.Exception;
                                    if (HitTestNode != null)
                                        TargetInst = HitTestNode.InstructionIndex;
                                    if (isFalseConnector)
                                        CurrentBehavior[_visualStateManager.DraggingInstance.InstructionIndex].Target2 = TargetInst;
                                    else
                                        CurrentBehavior[_visualStateManager.DraggingInstance.InstructionIndex].Target1 = TargetInst;

                                    UpdateGUI(CurrentBehavior);
                                    SelectViaInstructionScriptIndex(TargetInst);
                                }
                                break;
                            case VisualStateManager.DraggingActions.DraggingNode:
                                _visualStateManager.SetTREEDetail(_visualStateManager.DraggingInstance.InstructionIndex, _visualStateManager.DraggingInstance.Position);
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
            var info = new BhavInstructionInfo((ushort)InstructionScriptIndex);
            selectedNode = NodeMap[info];
            _selectedIndex = InstructionScriptIndex;
            SelectedInstChanged?.Invoke(this, new EventArgs());
        }

        void ClickNode(RuntimeTreeNode Clicked, PointF LocalPosition)
        {
            BhavInstNode.NodeAreas nodeClickRegion = BhavInstNode.GetNodeClickRegion(Clicked.Area, LocalPosition);
            BhavInstructionInfo focusNode = new BhavInstructionInfo(Clicked.InstructionIndex);
            bool referenced = focusNode.TryGetInstruction(CurrentBehavior, out _);

            switch (nodeClickRegion)
            {
                case BhavInstNode.NodeAreas.Body:
                    SelectNode(Clicked);
                    break;
                case BhavInstNode.NodeAreas.True:
                    if (referenced)
                        SelectViaInstructionScriptIndex(CurrentBehavior[Clicked.InstructionIndex].Target1);
                    break;
                case BhavInstNode.NodeAreas.False:
                    if (referenced)
                        SelectViaInstructionScriptIndex(CurrentBehavior[Clicked.InstructionIndex].Target2);
                    break;
                case BhavInstNode.NodeAreas.Comment:
                    string initialCommentText = "";
                    if (_visualStateManager.CurrentTree.TryGetValue(Clicked.InstructionIndex, out var persistentData))
                        initialCommentText = persistentData.Comment;
                    CommentDialog dlg = new CommentDialog(initialCommentText)
                    {
                        Owner = Application.OpenForms.Cast<Form>().FirstOrDefault()
                    };
                    dlg.ShowDialog();
                    if (dlg.DialogResult == DialogResult.OK)
                    {
                        _visualStateManager.SetTREEDetail(Clicked.InstructionIndex, dlg.UserComment);
                        Invalidate();
                    }
                    break;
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
                    i.Target1 = (ushort)BHAVTerminators.Exception;
                else if (i.Target2 == InstructionIndex.ScriptInstructionIndex)
                    i.Target2 = (ushort)BHAVTerminators.Exception;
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
                if (Index < (ushort)BHAVTerminators.Exception)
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
                if (Index < (ushort)BHAVTerminators.Exception)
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
            if (!reservedScriptInstances.Contains((ushort)BHAVTerminators.Exception))
                instructionLayers[instructionLayers.Keys.Last()].Instructions.Add(new BhavInstructionInfo((ushort)BHAVTerminators.Exception));

            return instructionLayers;
        }

        /// <summary>
        /// Calculates the node map and generates the complete visual tree.
        /// <para/>This can use persistent data from the <see cref="VisualStateManager.CurrentTree"/> property to prevent unwanted moving of nodes between calls
        /// </summary>
        /// <exception cref="IndexOutOfRangeException"></exception>
        private void BuildNodeMap()
        {
            RuntimeTreeNode AddNode(float x, float y, BhavInstructionInfo instInfo, int nodeIndexInLayer, int layer)
            {
                RuntimeTreeNode newNode = new RuntimeTreeNode(new PointF(x, y), new SizeF(RuntimeTreeNode.DefaultNodeWidth, RuntimeTreeNode.DefaultNodeHeight), instInfo.ScriptInstructionIndex, Color.FromArgb(255, 191, 205, 219), $"")
                {
                    HighlightMode = nodeIndexInLayer == 0 && layer == 0 ? RuntimeTreeNode.HighlightReasons.Entrypoint : RuntimeTreeNode.HighlightReasons.None,
                    Style = instInfo.ScriptInstructionIndex >= (ushort)BHAVTerminators.Exception ? RuntimeTreeNode.Styles.Control : RuntimeTreeNode.Styles.Primitive
                };                
                if (newNode.Style == RuntimeTreeNode.Styles.Primitive)
                { // virtual nodes are instruction nodes
                    BhavInstNode visualComponent = new BhavInstNode();
                    VisualMap.Add(instInfo, visualComponent);
                }
                else
                {
                    newNode.Size = new SizeF(RuntimeTreeNode.DefaultNodeWidth,25);
                }
                NodeMap.Add(instInfo, newNode);                
                return newNode;
            }

            int yMargin = _visualStateManager.DocumentXMargin;
            int xMargin = _visualStateManager.DocumentYMargin;

            if (!CurrentBehavior.Any()) return;

            Dictionary<int, TreeNodeLayerInfo> layers = _context.LayerMap = AssembleNodeLayers(CurrentBehavior);
            HashSet<int> checkedIndices = new HashSet<int>();

            //DO CONNECTED NODES FIRST
            for(int layer = 0; layer < layers.Count; layer++)
            {
                //foreach layer, add all nodes next to one another in order
                int y = (yMargin + RuntimeTreeNode.DefaultNodeHeight) * layer;
                int layerX = 400 - (RuntimeTreeNode.DefaultNodeWidth / 2); // start in the middle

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
                    int x = (layerX - (layerWidth / 2)) + (nodeIndexInLayer * (RuntimeTreeNode.DefaultNodeWidth + xMargin)) - (RuntimeTreeNode.DefaultNodeWidth / 2);

                    // attempt to get serialized visual state info (e.g. position on the node map, etc.) from the TREE instance
                    if (_visualStateManager.CurrentTree.TryGetPrimitiveValue(instInfo.ScriptInstructionIndex, out TREE.TREENodeEntry serializedVisualStateInfo))
                    {
                        if (serializedVisualStateInfo.HasUserPosition)
                        {
                            x = serializedVisualStateInfo.X;
                            y = serializedVisualStateInfo.Y;
                        }
                    }                    

                    RuntimeTreeNode newNode = AddNode(x, y, instInfo, nodeIndexInLayer, layer);

                    _visualStateManager.SetTREEDetail(instInfo.ScriptInstructionIndex, new PointF(x, y));
                }
            }
            //**

            //**SCAN FOR UNLINKED ENTRIES
            if (checkedIndices.Count != CurrentBehavior.Count)
            { // unlinked entries
                int x = 500;
                int layer = 0;
                for(ushort index = 0; index < CurrentBehavior.Count; index++)
                {
                    int y = (yMargin + RuntimeTreeNode.DefaultNodeHeight) * layer;
                    if (!checkedIndices.Contains(index))
                    {
                        var info = new BhavInstructionInfo(index);
                        if (!layers.ContainsKey(layer))
                            layers.Add(layer, new TreeNodeLayerInfo(layer));
                        layers[layer].Instructions.Add(info);

                        // attempt to get serialized visual state info (e.g. position on the node map, etc.) from the TREE instance
                        if (_visualStateManager.CurrentTree.TryGetPrimitiveValue(info.ScriptInstructionIndex, out TREE.TREENodeEntry serializedVisualStateInfo))
                        {
                            x = serializedVisualStateInfo.X;
                            y = serializedVisualStateInfo.Y;
                        }
                        else // update position in TREE
                            _visualStateManager.SetTREEDetail(info.ScriptInstructionIndex,new PointF(x,y));

                        RuntimeTreeNode unlinkedNode = AddNode(x, y, info, index, layer);
                        unlinkedNode.HighlightMode = RuntimeTreeNode.HighlightReasons.Unlinked;
                        layer++;
                        checkedIndices.Add(index);                        
                    }
                }
            }
            //**

            //finally, set all visual styles
            for (int layer = 0; layer < layers.Count; layer++)
            {
                List<BhavInstructionInfo> instSet = layers[layer].Instructions;
                for (int nodeIndex = 0; nodeIndex < instSet.Count; nodeIndex++)
                {
                    BhavInstructionInfo instInfo = instSet[nodeIndex];
                    
                    // update visual styling
                    if (instInfo.TryGetInstruction(CurrentBehavior, out Instruction simAnticsInstruction))
                    { // node
                        var newNode = NodeMap[instInfo];
                        newNode.Captions[0] += $"{((BhavWiz)simAnticsInstruction).ShortName}";
                    }
                    else
                    { // termination node
                        BHAVTerminators type = (BHAVTerminators)instInfo.ScriptInstructionIndex;
                        string Verb = "Return";
                        switch (type)
                        {
                            default:
                                throw new IndexOutOfRangeException("VISUAL NodeMap is STALE. An instruction was reference that has no node yet created for it.");
                            case BHAVTerminators.Exception:
                                //newNode.BackColor = Color.DarkRed;
                                //newNode.ForeColor = Color.White;
                                //Verb = "Throw";
                                break;
                            case BHAVTerminators.True:
                                //newNode.BackColor = Color.Green;
                                //newNode.ForeColor = Color.White;
                                break;
                            case BHAVTerminators.False:
                                //newNode.BackColor = Color.Red;
                                //newNode.ForeColor = Color.White;
                                break;
                        }
                        //newNode.Captions[0] += $"{Verb} {type}";
                    }
                }
            }
        }        

        private void CreateCameraTransition(PointF To, TimeSpan Time = default) => _visualStateManager.CreateCameraTransition(To, Time);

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
            bool IntDrawConnector(RectangleF SourceArea, RectangleF TargetArea, PointF OriginPoint, Color LineColor, int Thickness = 3, int ArrowSize = 3)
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
                    int startLayer = FindLayerByY((int)OriginPoint.Y, LayerMap);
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
            bool DrawConnector(RectangleF SourceArea, BhavInstructionInfo link, bool IsLeftSided, PointF OriginPoint, Color LineColor, int Thickness = 3, int ArrowSize = 3)
            {
                if (link.ScriptInstructionIndex >= (ushort)BHAVTerminators.Exception) // terminator routine
                {
                    BHAVTerminators type = (BHAVTerminators)link.ScriptInstructionIndex;
                    RectangleF area = new RectangleF(IsLeftSided ? SourceArea.X - 75 : (SourceArea.X + (75)), 
                        OriginPoint.Y + (_visualStateManager.DocumentYMargin / 2) - (25/2), 0, 25);
                    ControlNode.DrawRaw(e.Graphics, ref area, Color.White, type);
                    return IntDrawConnector(SourceArea, area, OriginPoint, LineColor, Thickness, ArrowSize); ;
                }
                if (NodeMap.TryGetValue(link, out RuntimeTreeNode currentTarget)) // try to find the target
                { // found target line logic
                    return IntDrawConnector(SourceArea, currentTarget.Area, OriginPoint, LineColor, Thickness, ArrowSize);
                }
                return false;
            }

            base.OnPaint(e);

            // manually draw controls to canvas
            // true node is left, false node is right

            if (_selectedIndex == -1)
                selectedNode = null;

            //set quality settings
            e.Graphics.SmoothingMode = SmoothingMode.HighQuality;
            e.Graphics.CompositingMode = CompositingMode.SourceOver;
            e.Graphics.CompositingQuality = CompositingQuality.HighQuality;

            int arrowSize = 3;
            int outlineSize = 5;

            //update matrix transformation
            using (Matrix world = _visualStateManager.GetMatrix())
                e.Graphics.Transform = world;

            //draw each node in the TREE
            foreach (KeyValuePair<ushort, TREE.TREENodeEntry> nodeInfo in _visualStateManager.CurrentTree)
            {
                RectangleF userArea = new RectangleF(nodeInfo.Value.X, nodeInfo.Value.Y, nodeInfo.Value.Width, nodeInfo.Value.Height);

                BhavInstructionInfo bhavInstruction = new BhavInstructionInfo((ushort)nodeInfo.Key);
                NodeMap.TryGetValue(bhavInstruction, out RuntimeTreeNode runtimeNode);
                bhavInstruction.TryGetInstruction(CurrentBehavior, out Instruction thisInstruction);
                bool instructionFound = thisInstruction != null; // an unlinked node in this case means cant be dereferenced back into an instruction.. happens with control nodes or comments and such

                // switch rendering technique
                switch (nodeInfo.Value.Type)
                {
                    case TREE.TREEBoxType.Primitive:
                        if (runtimeNode == null)
                            throw new NullReferenceException("Runtime state info for the node is NULL");

                        userArea = runtimeNode.Area;

                        //control nodes are special
                        if (bhavInstruction.ScriptInstructionIndex >= (ushort)BHAVTerminators.Exception)
                        {
                            ControlNode.DrawRaw(e.Graphics, ref userArea, runtimeNode == selectedNode ? Color.Orange : Color.White, (BHAVTerminators)bhavInstruction.ScriptInstructionIndex);
                            continue;
                        }
                        
                        if (!instructionFound)
                            throw new NullReferenceException("Instruction could not be found by index: " + nodeInfo.Key);

                        // instruction node here -- NON-VIRTUAL
                        BhavInstNode visualComponent = null;
                        if (VisualMap.ContainsKey(bhavInstruction)) // TreeNode.IsVirtual
                        { // get the visual component of the node
                            visualComponent = VisualMap[bhavInstruction];
                            visualComponent.NodeTitle = runtimeNode.Captions[0];
                            visualComponent.RightMarginText = runtimeNode.InstructionIndex.ToString("X");
                            visualComponent.AccentColor = runtimeNode.BackColor;
                            visualComponent.TextColor = runtimeNode.ForeColor;
                        }
                        RuntimeTreeNode.HighlightReasons hilighted = runtimeNode.HighlightMode;
                        if (runtimeNode == selectedNode)
                            hilighted = RuntimeTreeNode.HighlightReasons.Attention;
                        if (hilighted != RuntimeTreeNode.HighlightReasons.None)
                        { // draw hilite
                            Color hilightColor = runtimeNode.HighlightMode == RuntimeTreeNode.HighlightReasons.Entrypoint ? Color.DarkGreen : Color.Orange;
                            hilightColor = runtimeNode.HighlightMode == RuntimeTreeNode.HighlightReasons.Unlinked ? Color.Black : hilightColor;
                            using (Brush outlineBrush = new SolidBrush(hilightColor))
                                e.Graphics.FillRectangle(outlineBrush, new RectangleF(PointF.Subtract(userArea.Location, new Size(outlineSize, outlineSize)), new SizeF(userArea.Size.Width + (outlineSize * 2), (userArea.Size.Height + (outlineSize * 2)))));
                        }
                        using (Bitmap render = visualComponent?.Render())
                        {
                            if (render == null)
                            {
                                //draw the node itself visual component using the node model we built
                                using (Brush controlBgBrush = new SolidBrush(runtimeNode.BackColor))
                                    e.Graphics.FillRectangle(controlBgBrush, new RectangleF(userArea.Location, new SizeF(userArea.Width, userArea.Height)));
                                //draw the text on the node
                                using (Brush fontBrush = new SolidBrush(runtimeNode.ForeColor))
                                    e.Graphics.DrawString(runtimeNode.Captions[0], new Font("Microsoft Sans Serif", 12), fontBrush, runtimeNode.Position);
                            }
                            else e.Graphics.DrawImage(render, userArea.Location);
                        }

                        //draw arrows from this node to any other nodes
                        if (instructionFound)
                        {
                            int Thickness = 4;

                            //this is the dock position of the bottom of THIS NODE
                            PointF BotDock = new PointF(userArea.Location.X + userArea.Width / 4, (userArea.Location.Y + userArea.Height) - 5);

                            //TRUE
                            if (runtimeNode == _visualStateManager.DraggingInstance && _visualStateManager.DraggingAction == VisualStateManager.DraggingActions.DraggingTrueConnector)
                                DrawDraggingLine(BotDock, Color.Green, Thickness, arrowSize); // USER DRAGGING
                            else
                            { // Normal Draw Routine
                                BhavInstructionInfo link = new BhavInstructionInfo(thisInstruction.Target1);
                                DrawConnector(runtimeNode.Area, link, true, BotDock, Color.Green, Thickness, arrowSize);
                            }

                            //FALSE
                            BotDock = new PointF((userArea.Location.X + (userArea.Width / 4) * 3), (userArea.Location.Y + userArea.Height) - 5);
                            if (runtimeNode == _visualStateManager.DraggingInstance && _visualStateManager.DraggingAction == VisualStateManager.DraggingActions.DraggingFalseConnector)
                                DrawDraggingLine(BotDock, Color.Red, Thickness, arrowSize); // user dragging
                            else
                            { // Normal draw routine
                                BhavInstructionInfo link = new BhavInstructionInfo(thisInstruction.Target2);
                                DrawConnector(userArea, link, false, BotDock, Color.Red, Thickness, arrowSize);
                            }
                        }
                        break;
                    case TREE.TREEBoxType.Goto:
                        ControlNode.DrawRaw(e.Graphics, ref userArea, Color.Gray, Color.White, "GOTO", Color.Silver);
                        continue;
                    case TREE.TREEBoxType.True:                        
                        ControlNode.DrawRaw(e.Graphics, ref userArea, Color.LawnGreen, BHAVTerminators.True);
                        continue;
                    case TREE.TREEBoxType.False:
                        ControlNode.DrawRaw(e.Graphics, ref userArea, Color.Coral, BHAVTerminators.False);
                        continue;
                    case TREE.TREEBoxType.Label:
                    case TREE.TREEBoxType.Comment:                    
                        //draw the node itself visual component using the node model we built
                        using (Brush controlBgBrush = new SolidBrush(nodeInfo.Value.Type == TREE.TREEBoxType.Comment ? Color.DarkCyan : Color.Blue))
                            e.Graphics.FillRectangle(controlBgBrush, userArea);
                        //draw the text on the node
                        using (Brush fontBrush = new SolidBrush(Color.White))
                            e.Graphics.DrawString(string.IsNullOrWhiteSpace(nodeInfo.Value.Comment) ? nodeInfo.Value.Type.ToString() : nodeInfo.Value.Comment, new Font("Microsoft Sans Serif", 12), fontBrush, userArea.Location);
                        continue;
                }                

                //draw user comments
                { 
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
                        e.Graphics.DrawString(cleanedComment, new Font("Microsoft Sans Serif", 10), fontBrush, userArea.Location + new Size((int)(userArea.Width) + 10,0));
                }                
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

            SelectedIndex = index;
            UpdateGUI(CurrentBehavior);
        }

        public void MoveInst(int Index)
        {
            return; // no need.
        }

        public void Add(BhavUIAddType Type)
        {
            if (_selectedIndex >= CurrentBehavior.Count) throw new Exception("Internal failure: csel out of range");

            Instruction i = (_selectedIndex >= 0) ? CurrentBehavior[_selectedIndex].Clone() : new Instruction(CurrentBehavior);
            int newLine = (Type == BhavUIAddType.Default) ? CurrentBehavior.Count : _selectedIndex + 1;

            try
            {
                CurrentBehavior.Add(i);

                int index = CurrentBehavior.Count - 1;
                if (index != newLine)
                    CurrentBehavior.Move(index, newLine);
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
            
            var newNode = NodeMap[new BhavInstructionInfo((ushort)newLine)];
            newNode.Position = PointF.Add(selectedNode.Position, new SizeF(selectedNode.Width + 30,0));
            Invalidate();

            SelectViaInstructionScriptIndex(newLine);
        }
        /// <summary>
        /// Deletes the <see cref="SelectedIndex"/> <see cref="Instruction"/>, using the last node selected. See: <see cref="SelectNode(RuntimeTreeNode)"/>
        /// </summary>
        /// <param name="Type"></param>
        /// <exception cref="Exception"></exception>
        public void Delete(BhavUIDeleteType Type)
        {
            if (_selectedIndex < 0) throw new Exception("No current instruction");
            if (_selectedIndex >= CurrentBehavior.Count) throw new Exception("Internal failure: csel out of range");

            if (Type == BhavUIDeleteType.Pescado && _selectedIndex < CurrentBehavior.Count - 1)
            {
                foreach (Instruction i in CurrentBehavior)
                {
                    ushort t = (ushort)(_selectedIndex + 1);
                    if (i.Target1 == _selectedIndex) i.Target1 = t;
                    if (i.Target2 == _selectedIndex) i.Target2 = t;
                }
            }
            CurrentBehavior.RemoveAt(_selectedIndex);

            SelectViaInstructionScriptIndex(-1);
            UpdateGUI(CurrentBehavior);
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
