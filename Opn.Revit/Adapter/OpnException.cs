using System;

namespace Opn.Revit.Adapter
{

    internal class OpnException : Exception
    {
        public OpnException(string message) : base(message)
        {
        }
    }
}