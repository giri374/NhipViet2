
# AGENTS.md

# Unity Project Development Guidelines

## 1. Project Priorities

- Use C# as the primary development language.
- Prefer native Unity APIs and built-in systems.
- Prefer Unity's Component-based architecture.
- Write maintainable, extensible, reusable code.
- Keep systems modular and minimize dependencies.
- Prefer simple solutions over unnecessary abstractions.
- Follow the existing project architecture before introducing new patterns.
- Preserve existing functionality unless the task explicitly requires changes.

## 2. Important Development Rules

- Inspect the existing project before modifying anything.
- Understand the relationship between existing scripts, GameObjects,
  Components, Prefabs, and Scenes.
- Reuse existing systems whenever practical.
- Do not create duplicate systems or components with overlapping responsibilities.
- Do not rewrite large parts of the project for a small feature.
- Do not introduce external dependencies without approval.
- Do not upgrade Unity or packages without approval.
- Do not change project-wide settings unless explicitly requested.

## 3. C# Coding Standards

- Use PascalCase for classes, methods, properties, and public members.
- Use camelCase for local variables and private fields.
- Use meaningful and descriptive names.
- Keep classes focused on one primary responsibility.
- Prefer composition over inheritance.
- Avoid excessively large MonoBehaviour classes.
- Avoid unnecessary static classes and global state.
- Avoid unnecessary Singleton patterns.
- Use interfaces when they provide meaningful decoupling.
- Use events or UnityEvent when appropriate to decouple systems.
- Use SerializeField for Inspector configuration.
- Avoid exposing fields publicly without a clear reason.
- Avoid unnecessary Update() and FixedUpdate() methods.
- Cache component references when appropriate.
- Avoid unnecessary allocations in frequently executed methods.
- Handle null references and object lifecycle correctly.
- Avoid hidden dependencies between GameObjects.

## 4. Unity Component Architecture

- Prefer MonoBehaviour components for GameObject behaviours.
- Each component should have a clear and limited responsibility.
- Prefer attaching multiple focused components over creating one
  monolithic controller.
- Use ScriptableObject for shared configuration or data when appropriate.
- Use Prefabs for reusable GameObject configurations.
- Use interfaces to reduce direct dependencies between components.
- Use Unity lifecycle methods correctly:
  Awake, OnEnable, Start, Update, FixedUpdate, OnDisable, OnDestroy.
- Use FixedUpdate for physics-related operations when appropriate.
- Do not use FindObjectOfType, FindAnyObjectByType, or GameObject.Find
  repeatedly during gameplay.
- Avoid unnecessary runtime component creation.

## 5. Scene and Asset Protection

IMPORTANT:

- Do not modify existing Scenes unless explicitly requested.
- Do not modify existing Prefabs unless explicitly requested.
- Do not delete or rename existing GameObjects.
- Do not change Transform values of existing objects without permission.
- Do not change Lighting, Camera, Rendering, or Physics settings
  unless required by the task.
- Do not replace existing Assets unnecessarily.
- Do not reorganize the Asset folder without permission.
- Prefer creating new scripts and isolated Components.
- Prefer runtime configuration over unnecessary Scene modifications, except UI which must be authored in the Scene.
- If Editor modifications are required, identify the exact objects
  and properties that will change before executing them.
- Preserve existing references and serialized data.

If a task requires Scene or Prefab changes:
1. Inspect the target Scene or Prefab.
2. Identify the minimum required modifications.
3. Explain the planned changes.
4. Perform only the required modifications.
5. Verify the result in Unity Editor.
6. Report all affected objects and assets.

## 6. Script Organization

- Place project-owned scripts under Assets/_Project/Scripts/.
- Organize scripts by gameplay system or feature.
- Keep related scripts together.
- Avoid placing unrelated functionality in the same file.
- Use namespaces for larger systems where appropriate.
- Avoid unnecessary folder nesting.

Suggested structure:

Assets/_Project/Scripts/
    Core/
    Gameplay/
    Characters/
    Input/
    Camera/
    Physics/
    UI/
    Audio/
    Systems/
    Data/
    Utilities/

Adapt this structure to the existing project instead of
reorganizing everything automatically.

## 7. Unity Editor Automation

- Prefer Unity CLI and Unity Pipeline for Editor operations.
- Use Editor automation rather than manually editing Scene YAML.
- Prefer C# scripts and Editor APIs for repeatable setup tasks.
- Do not use MCP tools when an equivalent direct CLI command
  is available and more appropriate.
- Never assume an Editor operation succeeded without verification.
- Inspect Unity Console after important Editor modifications.
- Verify GameObject and Component configurations after creation.
- Save Scenes and Prefabs only when the task requires it.
- Do not automatically enter Play Mode unless needed.

## 8. Error Handling and Debugging

When an error occurs:

1. Read the complete error message.
2. Identify the source file and relevant code.
3. Inspect related scripts and dependencies.
4. Find the root cause.
5. Fix the smallest possible area.
6. Recompile and verify.
7. Check for new errors or regressions.

Do not hide errors using empty catch blocks.
Do not suppress warnings without understanding their causes.
Do not introduce temporary workarounds as permanent solutions.

## 9. Testing and Validation

After modifying code:

- Check C# compilation.
- Check Unity Console for errors.
- Run relevant EditMode tests when appropriate.
- Run relevant PlayMode tests when appropriate.
- Verify affected gameplay systems.
- Check that unrelated systems remain functional.
- Report tests that could not be executed.

Do not claim that a feature works without verification.

## 10. Package and Dependency Management

- Prefer built-in Unity functionality.
- Check installed packages before adding new dependencies.
- Do not install packages without approval.
- Do not modify Packages/manifest.json unnecessarily.
- Avoid dependencies that duplicate existing functionality.
- Document new dependencies and their purpose.

## 11. Git and Change Management

Before substantial changes:

- Inspect Git status.
- Identify existing user modifications.
- Never overwrite unrelated user changes.
- Avoid destructive Git operations.
- Do not reset, revert, or discard user changes without permission.
- Keep modifications focused and easy to review.

Do not commit or push unless explicitly requested.

## 12. Task Workflow

For every task:

1. Understand the request.
2. Inspect relevant files and project structure.
3. Identify the existing architecture.
4. Plan the smallest appropriate implementation.
5. Implement using C# where appropriate.
6. Use Unity Editor automation only when necessary.
7. Compile and test.
8. Inspect the resulting changes.
9. Summarize the work.

## 13. Final Response Requirements

After completing a task, briefly report:

- What was implemented.
- Which files were created or modified.
- Which Unity GameObjects, Components, Scenes, or Prefabs
  were changed, if any.
- Whether any packages or project settings were modified.
- Compilation and test results.
- Known limitations or remaining tasks.

Always explain important changes briefly.

If no Scene or Prefab modification was required,
explicitly state that existing Scenes and Prefabs were preserved.

## 14. Scene-authored UI

- Create and edit all UI as GameObjects under a Canvas in the Scene, so it can be easily adjusted in the Hierarchy and Inspector outside Play Mode.
- Do not create, build, or destroy UI hierarchies through runtime code when entering or running Play Mode.
- Store UI layout, anchors, sizes, fonts, colors, and visual styling on serialized Scene components.
- Runtime scripts may update UI content and state, such as text, values, and visibility, using explicit serialized references to the Scene UI.
- Use Unity Editor APIs or Editor automation for UI setup, then save and verify the resulting Scene objects and references.