using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityServiceLocator;

/// <summary>
/// 整合控制Blackboard和Arbiter，间接控制IExpert的注册
/// </summary>
namespace BlackboardSystem {
    public class BlackboardController : MonoBehaviour {
        [InlineEditor, SerializeField] BlackboardData blackboardData;
        readonly Blackboard blackboard = new Blackboard();
        readonly Arbiter arbiter = new Arbiter();

        void Awake() {
            ServiceLocator.Global.Register(this);

            if (blackboardData == null)
            {   
                // 调试用
                Debug.LogError("blackboardData 没有赋值！", this);
                return;
            }

            blackboardData.SetValuesOnBlackboard(blackboard);
            blackboard.Debug();
        }
        
        public Blackboard GetBlackboard() => blackboard;
        
        public void RegisterExpert(IExpert expert) => arbiter.RegisterExpert(expert);
        public void DeregisterExpert(IExpert expert) => arbiter.DeregisterExpert(expert);

        void Update() {
            // Execute all agreed actions from the current iteration
            foreach (var action in arbiter.BlackboardIteration(blackboard)) {
                action();
            }
        }
    }
}