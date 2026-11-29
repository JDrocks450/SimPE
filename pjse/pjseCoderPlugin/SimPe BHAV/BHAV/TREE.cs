using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static pjse.BHAV.TREENodeEntry;

namespace pjse.BHAV
{
    /// <summary>
    /// Compatible with the Sims 2 <see cref="TREE"/> chunk in Package files.
    /// </summary>
    public class TREENodeEntry
    {
        public enum TREEBoxType : ushort
        {
            Primitive = 0,
            True = 1,
            False = 2,
            Comment = 3,
            Label = 4,
            Goto = 5 //no comment size, roughly primitive sized (180, 48), pointer goes to Label
        }

        //**PJSE
        public bool HasUserPosition { get; set; } = false;
        public ushort NodeID { get; set; }
        //**

        public TREEBoxType Type { get; set; }
        public ushort Unknown { get; set; }
        public ushort Width { get; set; }
        public ushort Height { get; set; }
        public ushort X { get; set; }
        public ushort Y { get; set; }
        public ushort TrueConnection { get; set; }
        public ushort Special { get; set; }
        public ushort ErrorConnection { get; set; }
        public uint FalseConnection { get; set; } = 0xFFFFFFFF;
        /// <summary>
        /// 1 byte prefix
        /// </summary>
        public byte CommentLength { get; set; }
        /// <summary>
        /// 1 byte length prefix
        /// </summary>
        public String Comment { get; set; } = "";
        public uint TrailingZero { get; set; }

        public void Read(Stream Stream)
        {
            BinaryReader reader = new BinaryReader(Stream); // do not close base stream thats handled by the caller                
            Type = (TREEBoxType)reader.ReadUInt16();
            Unknown = reader.ReadUInt16();
            Width = reader.ReadUInt16();
            Height = reader.ReadUInt16();
            X = reader.ReadUInt16();
            Y = reader.ReadUInt16();
            ErrorConnection = reader.ReadUInt16();
            TrueConnection = reader.ReadUInt16();
            Special = reader.ReadUInt16();
            FalseConnection = reader.ReadUInt32();
            CommentLength = reader.ReadByte();
            if (CommentLength > 0)
                Comment = new String(reader.ReadChars(CommentLength));
            TrailingZero = reader.ReadUInt32();
            if (TrailingZero != 0)
                ;// throw new InvalidDataException($"Trailing Zero is not 0. Its: {TrailingZero}");
        }

        public static TREENodeEntry ReadFromStream(Stream stream)
        {
            TREENodeEntry entry = new TREENodeEntry();
            entry.Read(stream);
            return entry;
        }

        public string GetFullQualifiedString() => $"{nameof(TREENodeEntry)} Type: {Type} Tr: {TrueConnection:X} F: {FalseConnection:X} S: {Special:X} Unk: {Unknown:X} Unk2: {FalseConnection:X} \n{Comment}";

        public override string ToString()
        {
            return string.IsNullOrWhiteSpace(Comment) ? GetFullQualifiedString() : Comment;
        }

        public void Clone(TREENodeEntry Other)
        {
            Type = Other.Type;
            Unknown = Other.Unknown;
            Width = Other.Width;
            Height = Other.Height;
            X = Other.X;
            Y = Other.Y;
            TrueConnection = Other.TrueConnection;
            Special = Other.Special;
            ErrorConnection = Other.ErrorConnection;
            FalseConnection = Other.FalseConnection;
            CommentLength = Other.CommentLength;
            Comment = Other.Comment;
            TrailingZero = Other.TrailingZero;
        }
    }

    /// <summary>
    /// Represents a TREE IFF Chunk in The Sims 2 Package files, they are a development leftover that visualizes BHAV scripts in a way where developers can lay them out in a specific way
    /// <para/>
    /// <see cref="TREE"/> <c>implemented for nio2so by Bisquick</c>
    /// </summary>
    public class TREE<T> : Dictionary<ushort, T> where T : TREENodeEntry, new()
    {        
        private const string TREE_MAGIC = "EERT";

        public uint Version { get; private set; }        

        public TREE()
        {

        }

        public void Read(Stream Stream)
        {
            Stream.Seek(0x44, SeekOrigin.Current);

            BinaryReader reader = new BinaryReader(Stream); // do not close base stream thats handled by the caller
            Version = reader.ReadUInt32();
            string magic = new string(reader.ReadChars(4));
            if (magic != TREE_MAGIC)
                throw new InvalidDataException($"MAGIC must be {TREE_MAGIC}, this is: {magic}.");
            const int HEADER_LEN = 0x18;

            reader.BaseStream.Seek(HEADER_LEN - 0x8, SeekOrigin.Current);

            uint nodeAmount = reader.ReadUInt32();
            uint unknown = reader.ReadUInt32();

            ushort i = 0;

            while (reader.BaseStream.Position < reader.BaseStream.Length) {
                if (i >= nodeAmount)
                    break;
                T newNode = new T()
                {
                    NodeID = i
                };
                i++;
                newNode.Clone(TREENodeEntry.ReadFromStream(reader.BaseStream));
                Add((ushort)this.Count, newNode);
            }
        }

        internal void SetAllNodePositions(bool Value)
        {
            ushort[] indices = Keys.ToArray();
            foreach (ushort key in indices)
            {
                var info = this[key];
                info.HasUserPosition = Value;
            }
        }
        internal void ClearAllNodePositions() => SetAllNodePositions(false);

        internal bool TryGetPrimitiveValue(ushort scriptInstructionIndex, out T Primitive)
        {
            bool result = TryGetValue(scriptInstructionIndex, out Primitive);
            if (result)
                return Primitive.Type == TREEBoxType.Primitive;
            return false;
        }
    }
}
