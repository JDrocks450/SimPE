using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SimPe.Interfaces
{
    public interface ISimPEMainWindowPackageArg
    {
        Interfaces.Files.IPackageFile Package
        {
            get; set;
        }
        Interfaces.Files.IPackedFileDescriptor FileDescriptor
        {
            get; set;
        }
        bool ChangedPackage
        {
            get;
        }

        bool ChangedFile
        {
            get;
        }

        bool ChangedAny
        {
            get;
        }
    }
    public interface ISimPEMainWindow
    {        
        void ChangePackageFile(ISimPEMainWindowPackageArg pk);
    }
}
