using Fortress.Hero.Arm2;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>МОНЕТА уровня «Платформер 01» (2026-11-27; автор, эпизод 6: монеты «показывают путь», боковые ведут на обходы).
    /// Триггер-шар: взял телом или любой частью руки — монета засчитана в PfRun и плавно уходит (сжимается и поднимается за 0.3 с,
    /// без исчезновения скачком). Крутится вокруг вертикали, чтобы её было видно издали. Физику героя не трогает — только триггер.</summary>
    [RequireComponent(typeof(SphereCollider))]
    public class PfCoin : MonoBehaviour
    {
        public float radius = 0.12f, spin = 120f;
        const float Fade = 0.3f;
        bool taken; float t; Vector3 scale0, pos0;

        void Awake()
        {
            var sc = GetComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = radius;
            scale0 = transform.localScale; pos0 = transform.localPosition;
        }
        void OnEnable() { PfRun.Register(this); }
        void OnDisable() { if (!taken) PfRun.Unregister(this); }

        void OnTriggerEnter(Collider other)
        {
            if (taken || !PfRun.IsHero(other)) return;
            taken = true; GetComponent<Collider>().enabled = false;
            PfRun.Take(this);
        }

        void Update()
        {
            transform.Rotate(0f, spin * Time.deltaTime, 0f, Space.World);
            if (!taken) return;
            t += Time.deltaTime; float k = Mathf.Clamp01(t / Fade);
            transform.localScale = scale0 * (1f - k * k);
            transform.localPosition = pos0 + Vector3.up * (0.15f * k);
            if (k >= 1f) gameObject.SetActive(false);
        }

        /// <summary>Вернуть монету (новый забег).</summary>
        public void ResetCoin()
        {
            taken = false; t = 0f; transform.localScale = scale0; transform.localPosition = pos0;
            gameObject.SetActive(true); GetComponent<Collider>().enabled = true;
        }
    }
}
