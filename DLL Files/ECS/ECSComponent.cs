using System;
using System.Collections.Generic;
using System.Text;

namespace IA_Library_MK2.ECS
{
    public abstract class ECSComponent
    {
        private uint entityOwnerID = 0;

        public uint EntityOwnerID { get => entityOwnerID; set => entityOwnerID = value; }

        protected ECSComponent() { }

        public virtual void Dispose() { }
    }
}
