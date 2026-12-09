using System;
using System.Collections.Generic;
using MKFinal.Entities;

namespace MKFinal.World
{
    public class AlarmSystem
    {
        private readonly IEnumerable<BaseEntity> entities;

        public AlarmSystem(IEnumerable<BaseEntity> entities)
        {
            this.entities = entities;
        }

        public void RaiseAlarm()
        {
            foreach (BaseEntity entity in entities)
                entity.NotifyAlarmRaised();
        }

        public void ClearAlarm()
        {
            foreach (BaseEntity entity in entities)
                entity.NotifyAlarmCleared();
        }
    }
}