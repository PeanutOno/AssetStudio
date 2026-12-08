using System.Windows.Forms;
using AssetStudio;

namespace AssetStudioGUI
{
    internal class GameObjectTreeNode : TreeNode
    {
        public GameObject gameObject;
        public bool HasMesh { get; }
        public bool IsModelRoot { get; set; }
        public bool IsModelRelated { get; set; }

        public GameObjectTreeNode(GameObject gameObject)
        {
            this.gameObject = gameObject;
            Text = gameObject.m_Name;
            HasMesh = gameObject.m_MeshRenderer != null && gameObject.m_MeshFilter?.m_Mesh.TryGet(out _) == true
                || gameObject.m_SkinnedMeshRenderer?.m_Mesh.TryGet(out _) == true;
        }
    }
}
