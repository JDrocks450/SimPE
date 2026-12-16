using SimPe.Interfaces.Files;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SimPe
{
    public class RelatedFilesHelper
    {
        public class RelatedFilesGroup : List<IPackedFileDescriptor>
        {
            public RelatedFilesGroup(uint groupID, params IPackedFileDescriptor[] Files)
            {
                GroupID = groupID;
                this.AddRange(Files);
            }

            public uint GroupID { get; }

            public IPackedFileDescriptor[] All => ToArray();

            public static uint ToTypeID(string TypeNameID)
            {
                string text = TypeNameID;
                if (string.IsNullOrEmpty(text))
                {
                    return 0;
                }

                if (text.Length > 4)
                {
                    throw new ArgumentException("Text must be 4 characters or fewer to fit in a uint.", nameof(text));
                }

                byte[] bytes = Encoding.ASCII.GetBytes(text);

                // Big-endian: first character becomes the highest byte (bits 24..31)
                uint result = 0;
                for (int i = 0; i < bytes.Length; i++)
                {
                    int shift = (bytes.Length - 1 - i) * 8;
                    result |= (uint)bytes[i] << shift;
                }

                return result;

            }
            public IEnumerable<IPackedFileDescriptor> GetByTypeID(uint TypeID) => this.Where(x => x.Type == TypeID);
            public bool TryGetByTypeID(uint TypeID, out IEnumerable<IPackedFileDescriptor> Results) => (Results = GetByTypeID(TypeID)).Any();
            public bool TryGetByTypeIDName(string TypeIDName, out IPackedFileDescriptor[] Files)
            {
                Files = null;
                if (!TryGetByTypeID(ToTypeID(TypeIDName), out var results))
                    return false;
                Files = results.ToArray();
                return Files.Any();
            }
            public bool TryGetPieMenuFunctions(out IPackedFileDescriptor[] Files) => TryGetByTypeIDName("TTAB", out Files);
            public bool TryGetPieMenuStrings(out IPackedFileDescriptor[] Files) => TryGetByTypeIDName("TTAs", out Files);
        }
        public static RelatedFilesGroup ByGroup(IPackageFile Package, uint GroupID) => new RelatedFilesGroup(GroupID, Package.FindFilesByGroup(GroupID));
    }
}
