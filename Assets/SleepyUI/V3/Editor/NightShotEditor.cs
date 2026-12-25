using UnityEditor;
using UnityEngine;
[CustomEditor(typeof(NightShot))]
public class NightShotEditor:Editor
{
    public override void OnInspectorGUI(){
        DrawDefaultInspector();
        var s=(NightShot)target;
        var cam=Camera.main;
        if(!cam)return;
        if(GUILayout.Button("Preview on Main Camera")){
            Undo.RecordObjects(new Object[]{cam,cam.transform},"Preview");
            cam.transform.SetPositionAndRotation(s.transform.position,s.transform.rotation);
            cam.fieldOfView=s.fov;
        }
        if(GUILayout.Button("Copy Main Camera"))Copy(s,cam);
        if(GUILayout.Button("Copy Scene View")&&SceneView.lastActiveSceneView)Copy(s,SceneView.lastActiveSceneView.camera);
    }
    void Copy(NightShot s,Camera c){
        Undo.RecordObjects(new Object[]{s,s.transform},"Update shot");
        s.transform.SetPositionAndRotation(c.transform.position,c.transform.rotation);s.fov=c.fieldOfView;
    }
}
