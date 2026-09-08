using System.Collections.Generic;
using UnityEngine;

public class BaghchalNode : MonoBehaviour
{
    [HideInInspector] public int nodeIndex;
    [HideInInspector] public int col;
    [HideInInspector] public int row;
    [HideInInspector] public List<BaghchalNode> neighbors = new();
    [HideInInspector] public BaghchalPiece occupant;

    private GameObject _highlight;

    public bool IsEmpty => occupant == null;

    public void Init(int idx)
    {
        nodeIndex = idx;
        col = idx % 5;
        row = idx / 5;
    }

    public void BuildHighlight()
    {
        _highlight = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        _highlight.name = "NodeHighlight";
        _highlight.transform.SetParent(transform, false);
        _highlight.transform.localPosition = Vector3.zero;

        Destroy(_highlight.GetComponent<SphereCollider>());

        // Scale to fixed world diameter (~1.5cm) compensating for parent lossy scale
        float worldDiameter = 0.015f;
        Vector3 ls = transform.lossyScale;
        _highlight.transform.localScale = new Vector3(
            worldDiameter / Mathf.Max(ls.x, 0.0001f),
            worldDiameter / Mathf.Max(ls.y, 0.0001f),
            worldDiameter / Mathf.Max(ls.z, 0.0001f));

        var rend = _highlight.GetComponent<Renderer>();
        rend.material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        _highlight.SetActive(false);
    }

    public void ShowHighlight(bool show, Color color = default)
    {
        if (_highlight == null) return;
        _highlight.SetActive(show);
        if (show)
            _highlight.GetComponent<Renderer>().material.color =
                color == default ? Color.green : color;
    }
}
