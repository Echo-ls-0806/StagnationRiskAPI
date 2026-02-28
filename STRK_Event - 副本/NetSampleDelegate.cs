using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using U8Login;
using UFIDA.U8.Portal.Framework.Actions;

namespace STRK_Event
{
    public class NetSampleDelegate : IActionDelegate
    {

        #region IActionDelegate 成员

        public void Run(IAction action)
        {

        }


        public void SelectionChanged(IAction action, UFIDA.U8.Portal.Common.Core.ISelection selection)
        {
            //throw new Exception("The method or operation is not implemented.");
        }

        #endregion
    }
}
