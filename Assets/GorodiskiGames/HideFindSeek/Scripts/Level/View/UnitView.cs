using System;
using Game.Unit;
using Game.Utilities;
using UnityEngine;
using UnityEngine.AI;

namespace Game
{
    public sealed class UnitView : AnimationUnitView
    {
        public Action<UnitView> ON_CAUGHT;

        [SerializeField] private Transform _localTransform;
        [SerializeField] private SkinnedMeshRenderer _meshRenderer;
        [SerializeField] private NavMeshAgent _navMeshAgent;
        [SerializeField] private Collider _collider;

        public FieldOfView FieldOfView { get; internal set; }

        public void SetOutline(Material[] materials)
        {
            Material[] result = new Material[] { _meshRenderer.sharedMaterial };
            if (null != materials)
            {
                ArrayUtils.AddRange(ref result, materials.Length, materials);
            }
            _meshRenderer.materials = result;
        }

        public void ResetPath()
        {
            // 关卡场景为 Additive 加载，NavMesh 数据就绪存在时序差：
            // agent 可能已 enabled 但尚未落到 NavMesh 上，此时调用 ResetPath/SetDestination 会报错。
            // 先用小半径把 agent 落到最近的可行走面，失败则安全跳过。
            if (!_navMeshAgent.enabled)
                return;

            if (!_navMeshAgent.isOnNavMesh)
            {
                NavMeshHit hit;
                if (NavMesh.SamplePosition(_navMeshAgent.transform.position, out hit, 2f, NavMesh.AllAreas))
                    _navMeshAgent.Warp(hit.position);
                else
                    return;
            }

            _navMeshAgent.ResetPath();
        }

        public void NavMeshStatus(bool value)
        {
            _navMeshAgent.enabled = value;
        }

        public void SetNavMesh(float walkSpeed, float angularSpeed, float acceleration)
        {
            _navMeshAgent.speed = walkSpeed;
            _navMeshAgent.angularSpeed = angularSpeed;
            _navMeshAgent.acceleration = acceleration;
        }

        public void SetCollider(bool value)
        {
            _collider.enabled = value;
        }

        public void SetLayer(string layerLabel)
        {
            gameObject.layer = LayerMask.NameToLayer(layerLabel);
        }

        public void SetLabel(string name)
        {
            gameObject.name = name;
        }

        public void FireCaught()
        {
            ON_CAUGHT?.Invoke(this);
        }

        public void SetDestination(Vector3 destination)
        {
            if (!_navMeshAgent.enabled)
                return;

            if (!_navMeshAgent.isOnNavMesh)
            {
                NavMeshHit hit;
                if (NavMesh.SamplePosition(_navMeshAgent.transform.position, out hit, 2f, NavMesh.AllAreas))
                    _navMeshAgent.Warp(hit.position);
                else
                    return;
            }

            _navMeshAgent.SetDestination(destination);
        }

        public void SetScale(float scale)
        {
            _localTransform.localScale = Vector3.one * scale;
        }

        public void Visibility(bool value)
        {
            _meshRenderer.gameObject.SetActive(value);
        }
    }
}