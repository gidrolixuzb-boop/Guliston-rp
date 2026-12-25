using UnityEngine;

namespace Guliston.Combat
{
    /// <summary>
    /// Ballistik snaryad (RPG raketasi, tank snaryadi, samolyot raketasi).
    /// To'qnashuvda IDamageable obyektlarga to'g'ridan-to'g'ri yoki portlash radiusida zarar beradi.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/Combat/Projectile")]
    public sealed class Projectile : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float lifeSeconds = 6f;

        private float _damage;
        private float _speed;
        private float _explosionRadius;
        private float _explosionForce;
        private float _dieTime;
        private GameObject _attacker;
        private bool _launched;
        private Vector3 _velocity;

        public void Launch(
            Vector3 direction,
            float speed,
            float damage,
            float explosionRadius,
            float explosionForce,
            GameObject attacker)
        {
            Vector3 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;
            _speed = Mathf.Max(1f, speed);
            _damage = Mathf.Max(0f, damage);
            _explosionRadius = Mathf.Max(0f, explosionRadius);
            _explosionForce = Mathf.Max(0f, explosionForce);
            _attacker = attacker;
            _velocity = dir * _speed;
            _dieTime = Time.time + lifeSeconds;
            _launched = true;
            transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        private void Update()
        {
            if (!_launched)
            {
                return;
            }

            if (Time.time >= _dieTime)
            {
                Detonate(transform.position, -_velocity.normalized, null);
                return;
            }

            float dt = Time.deltaTime;
            Vector3 step = _velocity * dt;
            float dist = step.magnitude;
            if (dist > 0.0001f)
            {
                RaycastHit hit;
                if (Physics.Raycast(transform.position, step / dist, out hit, dist, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (_attacker != null && hit.collider != null && hit.collider.transform.IsChildOf(_attacker.transform))
                    {
                        transform.position += step;
                        return;
                    }

                    Detonate(hit.point, hit.normal, hit.collider);
                    return;
                }
            }

            transform.position += step;
        }

        private void Detonate(Vector3 hitPoint, Vector3 normal, Collider directCollider)
        {
            _launched = false;
            Vector3 hitDir = _velocity.sqrMagnitude > 0.0001f ? _velocity.normalized : transform.forward;

            if (_explosionRadius > 0.1f)
            {
                Collider[] hits = Physics.OverlapSphere(hitPoint, _explosionRadius, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < hits.Length; i++)
                {
                    Collider col = hits[i];
                    if (col == null)
                    {
                        continue;
                    }

                    float d = Vector3.Distance(hitPoint, col.ClosestPoint(hitPoint));
                    float falloff = Mathf.Clamp01(1f - d / _explosionRadius);
                    if (falloff <= 0f)
                    {
                        continue;
                    }

                    IDamageable damageable = col.GetComponentInParent<IDamageable>();
                    if (damageable != null && damageable.IsAlive)
                    {
                        damageable.ApplyDamage(_damage * falloff, hitPoint, hitDir, _attacker);
                    }

                    Rigidbody rb = col.attachedRigidbody;
                    if (rb != null && _explosionForce > 0f)
                    {
                        rb.AddExplosionForce(_explosionForce, hitPoint, _explosionRadius, 1.5f, ForceMode.Impulse);
                    }
                }
            }
            else if (directCollider != null)
            {
                IDamageable damageable = directCollider.GetComponentInParent<IDamageable>();
                if (damageable != null && damageable.IsAlive)
                {
                    damageable.ApplyDamage(_damage, hitPoint, hitDir, _attacker);
                }
            }

            Destroy(gameObject);
        }
    }
}
