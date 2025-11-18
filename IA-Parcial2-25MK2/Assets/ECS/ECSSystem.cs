using System;
using System.Collections.Generic;
using System.Text;

namespace IA_Library_MK2.ECS
{
    public abstract class ECSSystem
    {
        public void Run(float deltaTime)
        {
            PreExecute(deltaTime);
            Execute(deltaTime);
            PostExecute(deltaTime);
        }

        public abstract void Initialize();

        protected abstract void PreExecute(float deltaTime);

        protected abstract void Execute(float deltaTime);

        protected abstract void PostExecute(float deltaTime);
    }
}
