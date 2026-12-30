using System.IO;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace ImpossibleOdds
{
	/// <summary>
	/// Copies the agent skill that ships with the toolkit into the project's .agents/skills folder,
	/// and optionally .claude/skills, so that AI coding assistants working in the project know how to use the toolkit.
	/// Used from the Impossible Odds project settings page.
	/// </summary>
	internal static class AgentSkillInstaller
	{
		private const string SkillName = "impossible-odds-toolkit";
		private const string SkillFolderInPackage = "AgentSkill~";
		private const string EditorAssemblyName = "ImpossibleOdds.Editor";

		/// <summary>
		/// The shared location of the Agent Skills format, read by most coding agents.
		/// </summary>
		public const string SharedSkillsFolder = ".agents/skills";

		/// <summary>
		/// Claude Code reads its own folder only.
		/// </summary>
		public const string ClaudeSkillsFolder = ".claude/skills";

		/// <summary>
		/// Is the skill present in the given skills folder of the project?
		/// </summary>
		/// <param name="skillsFolder">The skills folder, relative to the project root, e.g. <see cref="SharedSkillsFolder"/>.</param>
		public static bool IsInstalled(string skillsFolder)
		{
			return File.Exists(Path.Combine(GetTargetPath(skillsFolder), "SKILL.md"));
		}

		/// <summary>
		/// Installs the skill to the shared skills folder, and optionally to the Claude Code skills folder.
		/// An existing copy is only replaced after confirmation.
		/// </summary>
		/// <param name="includeClaudeCode">Also install the skill to <see cref="ClaudeSkillsFolder"/>.</param>
		public static void Install(bool includeClaudeCode)
		{
			string packageRoot = GetPackageRoot();
			if (packageRoot == null)
			{
				Debug.LogError("Could not locate the Impossible Odds Toolkit package, so the agent skill can't be installed.");
				return;
			}

			string source = Path.Combine(packageRoot, SkillFolderInPackage, SkillName);
			if (!Directory.Exists(source))
			{
				Debug.LogError($"The agent skill was not found at '{source}'.");
				return;
			}

			InstallTo(source, GetTargetPath(SharedSkillsFolder));

			if (includeClaudeCode)
			{
				InstallTo(source, GetTargetPath(ClaudeSkillsFolder));
			}
		}

		private static string GetTargetPath(string skillsFolder)
		{
			string projectRoot = Directory.GetParent(Application.dataPath).FullName;
			return Path.Combine(projectRoot, skillsFolder, SkillName);
		}

		private static void InstallTo(string source, string target)
		{
			if (Directory.Exists(target))
			{
				bool replace = EditorUtility.DisplayDialog(
					"Install Agent Skill",
					$"An agent skill named '{SkillName}' already exists in this project:\n\n{target}\n\nReplace it with the version that ships with the installed toolkit?",
					"Replace",
					"Skip");

				if (!replace)
				{
					return;
				}

				Directory.Delete(target, true);
			}

			CopyDirectory(source, target);
			Debug.Log($"Installed the Impossible Odds Toolkit agent skill to '{target}'. Reinstall it after updating the toolkit to keep it in sync.");
		}

		/// <summary>
		/// The root folder of the toolkit on disk, whether it's installed through the package manager or copied into the Assets folder.
		/// </summary>
		private static string GetPackageRoot()
		{
			PackageInfo packageInfo = PackageInfo.FindForAssembly(typeof(AgentSkillInstaller).Assembly);
			if (packageInfo != null)
			{
				return packageInfo.resolvedPath;
			}

			// Not an installed package: the editor assembly definition lives in the Editor folder at the toolkit's root.
			string asmdefPath = CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(EditorAssemblyName);
			if (string.IsNullOrEmpty(asmdefPath))
			{
				return null;
			}

			DirectoryInfo editorFolder = Directory.GetParent(Path.GetFullPath(asmdefPath));
			return editorFolder?.Parent?.FullName;
		}

		private static void CopyDirectory(string source, string target)
		{
			Directory.CreateDirectory(target);

			foreach (string file in Directory.GetFiles(source))
			{
				// The skill folder carries meta files so it's included in a .unitypackage export. They don't belong with the skill.
				if (Path.GetExtension(file) == ".meta")
				{
					continue;
				}

				File.Copy(file, Path.Combine(target, Path.GetFileName(file)), true);
			}

			foreach (string directory in Directory.GetDirectories(source))
			{
				CopyDirectory(directory, Path.Combine(target, Path.GetFileName(directory)));
			}
		}
	}
}
