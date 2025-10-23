using Logger3_namespace;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Lib2
{
    public static class Informer
    {
        public static void Inform(string msg, object sender = null)
        {
            if(Inform_Others!= null)
            {
                Inform_Others(sender, new InformerEventArgs(msg));

            }
                
            Log3_static.Information(msg);
        }

        public static event EventHandler<InformerEventArgs> Inform_Others;
    }

    public class InformerEventArgs : EventArgs
    {
        public readonly string msg;

        public InformerEventArgs(string message)
        {
            msg = message;
        }
    }
}
