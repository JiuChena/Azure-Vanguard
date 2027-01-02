#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Core.Base.GAS.Editor
{
    /// <summary>创建能力配置、运行时数据和运行时脚本的编辑器工具。</summary>
    internal sealed partial class AbilityScriptCreatorWindow : EditorWindow
    {
        // 当前创建操作使用的目标文件夹资产路径。
        private string _targetFolderPath;
        // 沿用当前工程最常见的能力命名空间，允许为新模块指定其他命名空间。
        private string _targetNamespace;
        // 当前待生成能力的 C# 类型名称。
        private string _abilityName = string.Empty;
        // 用于让窗口打开后直接编辑能力名称。
        private bool _focusAbilityName;

        /// <summary>验证目标文件夹后打开能力脚本创建窗口。</summary>
        [MenuItem("Tools/GAS/Create New Ability Scripts")]
        private static void OpenWindow()
        {
            if (!TryGetSelectedTargetFolder(out string targetFolderPath)) return;

            AbilityScriptCreatorWindow window =
                GetWindow<AbilityScriptCreatorWindow>("Create New Ability Scripts");
            window._targetFolderPath = targetFolderPath;
            window._targetNamespace = TypeCache.GetTypesDerivedFrom<AbilityRuntime>()
                .Where(type => !type.IsAbstract && !string.IsNullOrEmpty(type.Namespace))
                .GroupBy(type => type.Namespace)
                .OrderByDescending(group => group.Count())
                .ThenBy(group => group.Key, StringComparer.Ordinal)
                .Select(group => group.Key)
                .FirstOrDefault() ?? "Gameplay.GAS";
            window._abilityName = string.Empty;
            window._focusAbilityName = true;
            window.minSize = new Vector2(400f, 200f);
            window.ShowUtility();
        }

        /// <summary>绘制能力名称输入和脚本生成操作界面。</summary>
        private void OnGUI()
        {
            EditorGUILayout.LabelField("Create New Ability Scripts", EditorStyles.boldLabel);
            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField("Target Folder", _targetFolderPath ?? string.Empty);
            _targetNamespace = EditorGUILayout.TextField("Namespace", _targetNamespace);

            GUI.SetNextControlName("AbilityNameField");
            _abilityName = EditorGUILayout.TextField("Ability Name", _abilityName);
            if (_focusAbilityName)
            {
                EditorGUI.FocusTextInControl("AbilityNameField");
                _focusAbilityName = false;
            }

            EditorGUILayout.Space(8f);
            using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(_abilityName)))
            {
                if (GUILayout.Button("Create Scripts", GUILayout.Height(28f)))
                    CreateAbilityScripts();
            }
        }

        /// <summary>创建能力子文件夹并写入三份能力脚本。</summary>
        private void CreateAbilityScripts()
        {
            string abilityName = _abilityName.Trim();
            if (!IsValidAbilityName(abilityName, out string validationError))
            {
                ShowError(validationError);
                return;
            }

            string targetNamespace = (_targetNamespace ?? string.Empty).Trim();
            if (targetNamespace.Split('.').Any(part => !IsValidAbilityName(part, out _)))
            {
                ShowError("命名空间必须由有效的 C# 标识符组成，用点分隔。");
                return;
            }

            if (!AssetDatabase.IsValidFolder(_targetFolderPath))
            {
                ShowError("目标文件夹已不存在，请重新选择一个 Assets 下的文件夹。");
                Close();
                return;
            }

            string abilityFolderPath = $"{_targetFolderPath}/{abilityName}";
            string[] fileNames = GetGeneratedFileNames(abilityName);
            string[] assetPaths = new string[fileNames.Length];
            for (int index = 0; index < fileNames.Length; index++)
                assetPaths[index] = $"{abilityFolderPath}/{fileNames[index]}";

            if (!ValidateOutputPaths(abilityFolderPath, assetPaths)) return;

            // 目标子文件夹不存在时由 AssetDatabase 创建，已存在时复用它。
            if (!AssetDatabase.IsValidFolder(abilityFolderPath))
            {
                AssetDatabase.CreateFolder(_targetFolderPath, abilityName);
                AssetDatabase.Refresh();
            }

            if (!AssetDatabase.IsValidFolder(abilityFolderPath))
            {
                ShowError($"无法创建能力文件夹：{abilityFolderPath}");
                return;
            }

            string absoluteFolderPath = AssetPathToAbsolutePath(abilityFolderPath);
            try
            {
                Directory.CreateDirectory(absoluteFolderPath);
                WriteGeneratedScripts(absoluteFolderPath, abilityName, targetNamespace, fileNames);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                ShowError($"生成能力脚本失败：{exception.Message}");
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.SaveAssets();
            SelectGeneratedFolder(abilityFolderPath, assetPaths[0]);
            Close();
        }

        /// <summary>验证输出文件夹和文件路径，避免覆盖已有代码。</summary>
        private bool ValidateOutputPaths(string abilityFolderPath, IReadOnlyList<string> assetPaths)
        {
            if (AssetDatabase.IsValidFolder(abilityFolderPath))
            {
                for (int index = 0; index < assetPaths.Count; index++)
                {
                    if (!File.Exists(AssetPathToAbsolutePath(assetPaths[index]))) continue;
                    ShowError($"目标文件已存在，生成已中止：{assetPaths[index]}");
                    return false;
                }
            }

            return true;
        }

        /// <summary>获取当前 Project 窗口选中的 Assets 文件夹。</summary>
        /// <param name="targetFolderPath">合法时返回选中文件夹的资产路径。</param>
        /// <returns>选中合法目标文件夹时返回 true。</returns>
        private static bool TryGetSelectedTargetFolder(out string targetFolderPath)
        {
            targetFolderPath = null;
            UnityEngine.Object selectedObject = Selection.activeObject;
            string selectedAssetPath = selectedObject == null
                ? null
                : AssetDatabase.GetAssetPath(selectedObject);

            if (string.IsNullOrWhiteSpace(selectedAssetPath) ||
                !selectedAssetPath.StartsWith("Assets", StringComparison.Ordinal) ||
                !AssetDatabase.IsValidFolder(selectedAssetPath))
            {
                ShowError("请先在 Project 窗口中选中 Assets 下的目标文件夹。");
                return false;
            }

            targetFolderPath = selectedAssetPath.Replace("\\", "/").TrimEnd('/');
            return true;
        }

        /// <summary>校验能力名称是否同时满足文件夹和 C# 类型命名要求。</summary>
        private static bool IsValidAbilityName(string abilityName, out string validationError)
        {
            if (string.IsNullOrWhiteSpace(abilityName))
            {
                validationError = "能力名称不能为空。";
                return false;
            }

            if (!IsIdentifierStart(abilityName[0]))
            {
                validationError = "能力名称首字符必须是英文字母或下划线。";
                return false;
            }

            for (int index = 1; index < abilityName.Length; index++)
            {
                if (IsIdentifierPart(abilityName[index])) continue;
                validationError = "能力名称只能包含英文字母、数字和下划线。";
                return false;
            }

            if (CSharpKeywords.Contains(abilityName))
            {
                validationError = $"能力名称不能使用 C# 关键字：{abilityName}。";
                return false;
            }

            validationError = null;
            return true;
        }

        /// <summary>将能力名称转换为配置、运行时数据和运行时脚本文件名。</summary>
        private static string[] GetGeneratedFileNames(string abilityName)
        {
            return new[]
            {
                $"{abilityName}AbilitySO.cs",
                $"{abilityName}AbilityRuntimeData.cs",
                $"{abilityName}AbilityRuntime.cs"
            };
        }

        /// <summary>写入能力配置、运行时数据和运行时脚本模板。</summary>
        private static void WriteGeneratedScripts(
            string absoluteFolderPath,
            string abilityName,
            string targetNamespace,
            IReadOnlyList<string> fileNames)
        {
            UTF8Encoding encoding = new UTF8Encoding(false);
            string[] contents =
            {
                BuildAbilitySO(abilityName, targetNamespace),
                BuildAbilityRuntimeData(abilityName, targetNamespace),
                BuildAbilityRuntime(abilityName, targetNamespace)
            };

            for (int index = 0; index < fileNames.Count; index++)
            {
                string filePath = Path.Combine(absoluteFolderPath, fileNames[index]);
                File.WriteAllText(filePath, contents[index], encoding);
            }
        }

        /// <summary>将 Assets 资产路径转换为当前项目的绝对路径。</summary>
        private static string AssetPathToAbsolutePath(string assetPath)
        {
            string relativePath = assetPath.Substring("Assets".Length).TrimStart('/', '\\');
            return Path.GetFullPath(Path.Combine(Application.dataPath, relativePath));
        }

        /// <summary>选中并定位生成的能力文件夹。</summary>
        private static void SelectGeneratedFolder(string folderPath, string firstAssetPath)
        {
            UnityEngine.Object folder = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(folderPath);
            UnityEngine.Object target = folder ?? AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(firstAssetPath);
            if (target == null) return;

            Selection.activeObject = target;
            EditorGUIUtility.PingObject(target);
        }

        /// <summary>显示创建流程错误并保留窗口供用户修正输入。</summary>
        private static void ShowError(string message)
        {
            Debug.LogError(message);
            EditorUtility.DisplayDialog("Create New Ability Scripts", message, "OK");
        }

        /// <summary>判断字符是否可以作为 C# 标识符首字符。</summary>
        private static bool IsIdentifierStart(char character)
        {
            return character == '_' || character >= 'A' && character <= 'Z' || character >= 'a' && character <= 'z';
        }

        /// <summary>判断字符是否可以作为 C# 标识符后续字符。</summary>
        private static bool IsIdentifierPart(char character)
        {
            return IsIdentifierStart(character) || character >= '0' && character <= '9';
        }

        // C# 关键字集合，用于阻止生成无法编译的类型名称。
        private static readonly HashSet<string> CSharpKeywords = new HashSet<string>(StringComparer.Ordinal)
        {
            "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked",
            "class", "const", "continue", "decimal", "default", "delegate", "do", "double", "else",
            "enum", "event", "explicit", "extern", "false", "finally", "fixed", "float", "for",
            "foreach", "goto", "if", "implicit", "in", "int", "interface", "internal", "is", "lock",
            "long", "namespace", "new", "null", "object", "operator", "out", "override", "params",
            "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short",
            "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true",
            "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "virtual",
            "void", "volatile", "while", "add", "alias", "ascending", "async", "await", "by", "descending",
            "dynamic", "equals", "from", "get", "global", "group", "into", "join", "let", "nameof",
            "notnull", "on", "orderby", "partial", "remove", "select", "set", "unmanaged", "value",
            "var", "when", "where", "with", "yield"
        };
    }
}
#endif
