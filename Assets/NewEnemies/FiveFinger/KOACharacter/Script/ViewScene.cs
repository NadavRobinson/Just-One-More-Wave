using UnityEngine;
using System.Collections.Generic;

// Demo scene controller for FiveFinger Spine characters.
// Spine dependency removed so the rest of the project can compile.
// Do not use CharacterScene for gameplay — use standard SpriteRenderer enemies instead.
public class ViewScene : MonoBehaviour
{
    private static ViewScene m_instance;

    public static ViewScene Instance => m_instance;

    public GameObject[] m_list = new GameObject[20];
    public FFGrid m_grid;

    private readonly List<ViewUnit> m_unitList = new List<ViewUnit>();

    public void Awake()
    {
        m_instance = this;
    }

    public void Start()
    {
        Debug.LogWarning(
            "FiveFinger ViewScene is a Spine demo only and is disabled in this project. " +
            "Import spine-unity if you need Turner animations, or use Brackeys/Dark Fantasy sprites for enemies.");
    }

    public void AttackAnimation() { }
    public void SkillAnimation() { }
    public void WalkAnimation() { }
    public void SetAnimation(string aniName) { }
    public void ChangePSkin1() { }
    public void ChangePSkin2() { }
    public void ChangePSkin3() { }
    public void ChangePSkin4() { }
    public void ChangePSkin5() { }
    public void ChangePSkin6() { }
    public void ChangeESkin1() { }
    public void ChangeESkin2() { }
    public void ChangeESkin3() { }
    public void ChangeESkin4() { }
    public void ChangeESkin5() { }
    public void ChangeESkin6() { }
    public void ChangeSkin(string skinName) { }
}
