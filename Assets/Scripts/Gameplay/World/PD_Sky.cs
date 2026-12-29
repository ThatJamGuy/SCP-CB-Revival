using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

public class PD_Sky : MonoBehaviour {
    [SerializeField] private float rotationSpeed;
    [SerializeField] private float rockParentRotationSpeed;
    [SerializeField] private float rockRotationSpeed;

    [Header("References")]
    [SerializeField] private GameObject skyRocksParent;
    [SerializeField] private GameObject[] skyRocks;

    private Volume m_volume;
    private HDRISky m_sky;

    private int[] m_rockRotationDirs;

    private void Start() {
        m_volume = GetComponent<Volume>();
        if (m_volume == null || m_volume.profile == null) return;

        m_volume.profile.TryGet(out m_sky);

        m_rockRotationDirs = new int[skyRocks.Length];
        for (int i = 0; i < skyRocks.Length; i++) {
            m_rockRotationDirs[i] = Random.Range(0, 2) == 0 ? -1 : 1;
        }
    }

    private void Update() {
        m_sky.rotation.value += rotationSpeed * Time.deltaTime;
        if (m_sky.rotation.value >= 360) m_sky.rotation.value = 0;

        skyRocksParent.transform.Rotate(Vector3.up, -rockParentRotationSpeed * Time.deltaTime);

        for (int i = 0; i < skyRocks.Length; i++) {
            skyRocks[i].transform.Rotate(0, rockRotationSpeed * m_rockRotationDirs[i] * Time.deltaTime, 0, Space.Self);
        }
    }
}