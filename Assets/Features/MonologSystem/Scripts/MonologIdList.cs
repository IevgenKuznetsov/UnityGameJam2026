using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Features.MonologSystem
{
    [Serializable]
    public class MonologIdList
    {
        [SerializeField]
        [ValueDropdown("@Features.MonologSystem.MonologConfig.GetAllMonologIds()")]
        private List<string> _ids = new();

        public List<string> Ids => _ids;
    }
}
