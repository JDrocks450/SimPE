using SimPe.Interfaces.Plugin;
using SimPe.PackedFiles.Wrapper;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace pjse
{
    public class TreeEntry : pjse.ExtendedWrapperItem<Tree, TreeEntry>
    {

    }
    public class Tree
        : pjse.ExtendedWrapper<TreeEntry, Tree> //AbstractWrapper				//Implements some of the default Behaviur of a Handler, you can Implement yourself if you want more flexibility!
        , IFileWrapper                  //This Interface is used when loading a File
        , IFileWrapperSaveExtension     //This Interface (if available) will be used to store a File
                                        //,IPackedFileProperties		//This Interface can be used by thirdparties to retrive the FIleproperties, however you don't have to implement it!
    {
        #region AbstractWrapper Member
        public override bool CheckVersion(uint version)
        {
            if ((version == 0012) //0.00
                || (version == 0013) //0.10
                )
            {
                return true;
            }

            return false;
        }

        protected override IPackedFileUI CreateDefaultUIHandler()
        {
            MessageBox.Show("Hi! Open this file by opening its corresponding BHAV and the layout will appear. Thanks! - Bisquick");
            return null;
        }

        /// <summary>
        /// Returns a Human Readable Description of this Wrapper
        /// </summary>
        /// <returns>Human Readable Description</returns>
        protected override IWrapperInfo CreateWrapperInfo()
        {
            ///
            /// TODO: Change the Description passed here
            ///
            return new AbstractWrapperInfo(
                "PJSE TREE Wrapper",
                "Bisquick (Jeremy)",
                "View developer TREE resources",
                3
                );
        }

        /// <summary>
        /// Serializes a the Attributes stored in this Instance to the BinaryStream
        /// </summary>
        /// <param name="writer">The Stream the Data should be stored to</param>
        /// <remarks>
        /// Be sure that the Position of the stream is Proper on
        /// return (i.e. must point to the first Byte after your actual File)
        /// </remarks>
        protected override void Serialize(System.IO.BinaryWriter writer)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Unserializes a BinaryStream into the Attributes of this Instance
        /// </summary>
        /// <param name="reader">The Stream that contains the FileData</param>
        protected override void Unserialize(System.IO.BinaryReader reader)
        {
            
        }

        #endregion
        /// <summary>
		/// Returns a list of File Type this Plugin can process
		/// </summary>
        public uint[] AssignableTypes { get { return new uint[] { 0 }; } }

        /// <summary>
        /// Returns the Signature that can be used to identify Files processable with this Plugin
        /// </summary>
        public byte[] FileSignature
        {
            get
            {
                return new byte[0];
            }
        }
    }
}
