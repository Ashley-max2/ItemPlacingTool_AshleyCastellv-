using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class VentanaInstanciacion : EditorWindow
{
    private List<GameObject> listaPrefabs = new List<GameObject>();

    
    private int indicePrefabActivo = -1;

    private Transform objetoPadre = null;

    
    private GameObject ultimaInstancia = null;

    
    private Vector2 posicionRatonAnterior;

    private float velocidadRotacion = 1.5f;

    private Vector2 scrollPrefabs;

    [MenuItem("Eines/Ventana Instanciació")]
    public static void MostrarVentana()
    {
        VentanaInstanciacion ventana = GetWindow<VentanaInstanciacion>("Instanciació d'Objectes");
        ventana.minSize = new Vector2(300, 450);
        ventana.Show();
    }

    private void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
    }

    private void OnGUI()
    {
        GUILayout.Space(8);
        GUIStyle estilTitol = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 14,
            alignment = TextAnchor.MiddleCenter
        };
        GUILayout.Label("Eina d'Instanciació de Prefabs", estilTitol);
        GUILayout.Space(6);
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);

        GUILayout.Label("Prefabs disponibles:", EditorStyles.boldLabel);

        scrollPrefabs = EditorGUILayout.BeginScrollView(scrollPrefabs, GUILayout.Height(160));
        for (int i = 0; i < listaPrefabs.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();

            bool esActivo = (i == indicePrefabActivo);
            GUIStyle estilBoton = esActivo
                ? new GUIStyle(EditorStyles.miniButtonLeft) { fontStyle = FontStyle.Bold }
                : EditorStyles.miniButtonLeft;

            if (GUILayout.Button(
                    (esActivo ? "▶ " : "   ") + (listaPrefabs[i] != null ? listaPrefabs[i].name : "(buit)"),
                    estilBoton))
            {
                indicePrefabActivo = i;
            }

            if (GUILayout.Button("✕", EditorStyles.miniButtonRight, GUILayout.Width(24)))
            {
                listaPrefabs.RemoveAt(i);
                if (indicePrefabActivo >= listaPrefabs.Count)
                    indicePrefabActivo = listaPrefabs.Count - 1;
                break;
            }

            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();

        GUILayout.Space(4);
        GameObject nouPrefab = (GameObject)EditorGUILayout.ObjectField(
            "Afegir prefab:", null, typeof(GameObject), false);
        if (nouPrefab != null && !listaPrefabs.Contains(nouPrefab))
        {
            listaPrefabs.Add(nouPrefab);
        }

        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);

        GUILayout.Label("Objecte pare a l'escena:", EditorStyles.boldLabel);
        objetoPadre = (Transform)EditorGUILayout.ObjectField(
            "Pare:", objetoPadre, typeof(Transform), true);

        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);

        GUILayout.Label("Paràmetres:", EditorStyles.boldLabel);
        velocidadRotacion = EditorGUILayout.Slider("Velocitat rotació:", velocidadRotacion, 0.1f, 10f);

        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        GUILayout.Label("Estat:", EditorStyles.boldLabel);

        if (indicePrefabActivo >= 0 && indicePrefabActivo < listaPrefabs.Count && listaPrefabs[indicePrefabActivo] != null)
        {
            EditorGUILayout.HelpBox(
                $"Prefab actiu: {listaPrefabs[indicePrefabActivo].name}\n" +
                $"Pare: {(objetoPadre != null ? objetoPadre.name : "Arrel de l'escena")}\n" +
                "Fes clic a l'escena per instanciar.\nArrossega el ratolí per orientar l'última instància.",
                MessageType.Info);
        }
        else
        {
            EditorGUILayout.HelpBox(
                "Selecciona un prefab de la llista per activar-lo.",
                MessageType.Warning);
        }

        GUILayout.Space(6);
        GUI.enabled = ultimaInstancia != null;
        if (GUILayout.Button("Eliminar última instància"))
        {
            Undo.DestroyObjectImmediate(ultimaInstancia);
            ultimaInstancia = null;
        }
        GUI.enabled = true;
    }

    private void OnSceneGUI(SceneView vistaEscena)
    {
        Event eventoActual = Event.current;

        if (indicePrefabActivo < 0 || indicePrefabActivo >= listaPrefabs.Count)
            return;
        GameObject prefabActivo = listaPrefabs[indicePrefabActivo];
        if (prefabActivo == null)
            return;

        if (eventoActual.type == EventType.MouseDown && eventoActual.button == 0
            && !eventoActual.alt)
        {
            
            Vector3 posicionMundo = ObtenerPosicionMundo(eventoActual.mousePosition, vistaEscena);

            
            GameObject nuevaInstancia = (GameObject)PrefabUtility.InstantiatePrefab(prefabActivo);
            Undo.RegisterCreatedObjectUndo(nuevaInstancia, $"Instanciar {prefabActivo.name}");

            nuevaInstancia.transform.position = posicionMundo;

            if (objetoPadre != null)
                nuevaInstancia.transform.SetParent(objetoPadre, true);

            ultimaInstancia = nuevaInstancia;
            posicionRatonAnterior = eventoActual.mousePosition;

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                nuevaInstancia.scene);

            eventoActual.Use();
            Repaint();
        }

        if (eventoActual.type == EventType.MouseDrag && eventoActual.button == 0
            && !eventoActual.alt && ultimaInstancia != null)
        {
            float deltX = eventoActual.mousePosition.x - posicionRatonAnterior.x;

            Undo.RecordObject(ultimaInstancia.transform, "Orientar instància");
            ultimaInstancia.transform.Rotate(Vector3.up, deltX * velocidadRotacion, Space.World);

            posicionRatonAnterior = eventoActual.mousePosition;
            eventoActual.Use();
        }

        if (eventoActual.type == EventType.MouseUp && eventoActual.button == 0)
        {
        }

        if ((eventoActual.type == EventType.MouseDown || eventoActual.type == EventType.MouseDrag)
            && eventoActual.button == 0 && !eventoActual.alt
            && indicePrefabActivo >= 0)
        {
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
        }
    }

    private Vector3 ObtenerPosicionMundo(Vector2 posicionRaton, SceneView vistaEscena)
    {
        
        Ray rayo = HandleUtility.GUIPointToWorldRay(posicionRaton);

        
        if (Physics.Raycast(rayo, out RaycastHit impacto))
        {
            return impacto.point;
        }

        Plane planoHorizontal = new Plane(Vector3.up, Vector3.zero);
        if (planoHorizontal.Raycast(rayo, out float distancia))
        {
            return rayo.GetPoint(distancia);
        }
        return rayo.GetPoint(10f);
    }
}
