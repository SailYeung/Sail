# METRO POLICE — Unity 首次生成与 Android 验收

## 资源包

GitHub Actions 的 **Generate Metro Police Blender Blockout** 工作流产出资源包。资源包结构包含：

- `MetroCity_Blockout.fbx`、`MetroCity_Blockout.blend`、`MetroCity_Blockout.glb`
- `RoadNetwork.json`
- 五个角色 FBX：Officer、Civilian、Civilian_Alt、Driver、Suspect
- `Districts/District_0_0.fbx` 至 `District_2_2.fbx`（九个分区）
- 角色 PBR PNG 贴图

将 ZIP 解压到 Unity 项目的 `Assets/Generated/`，最终目录应类似：

```
Assets/Generated/
  MetroCity_Blockout.fbx
  RoadNetwork.json
  Officer_Proxy.fbx
  Civilian_Proxy.fbx
  Civilian_Alt_Proxy.fbx
  Driver_Proxy.fbx
  Suspect_Proxy.fbx
  Districts/
    District_0_0.fbx
    ...
    District_2_2.fbx
```

不要把 `Districts` 文件夹再套一层；九个 FBX 必须直接位于 `Assets/Generated/Districts/`。

## Unity Editor 生成顺序

项目版本：Unity 6000.0.33f1。安装 Android Build Support、Android SDK & NDK Tools、OpenJDK。

1. 打开项目，等待 FBX 与贴图导入完成。
2. 运行 `METRO POLICE/Import Generated FBX Assets & Create Prefabs`。
3. 运行 `METRO POLICE/Build First Playable World (All Steps)`。
4. 检查 Console：五种角色 Prefab、九个分区场景、九份分区 NavMeshData、原型场景和所有序列化引用均须通过。
5. 检查 `Assets/Scenes/World/District_0_0.unity` 至 `District_2_2.unity` 均存在并加入 Build Settings。
6. 打开 `Assets/Scenes/MetroPolice_Prototype.unity`，运行 `METRO POLICE/Validate Active Prototype Scene` 和 `METRO POLICE/Validate District Scene Setup`。
7. 进入 Play Mode，验证角色移动、九区加载/卸载、跨区导航、交通、红绿灯、拦停、嫌疑人互动、追捕、支援、直升机和拖车。

原型场景只保留玩家、玩法系统和分区加载器，不再实例化整座城市 FBX。九个 District 场景负责提供城市静态几何，避免完整城市与分区重复绘制。

## Android 构建

1. 运行 `METRO POLICE/Configure Android ARM64 Build`。
2. 等待 Unity 切换 Android Build Target 完成。
3. 运行 `METRO POLICE/Build Android ARM64 APK`。
4. APK 预期输出到 `Builds/Android/METRO_POLICE.apk`。
5. 安装到 OnePlus 13，测试横屏、触控摇杆、车辆控制、帧率、内存、温度和连续运行稳定性。

## 验收边界

GitHub C# workflow 只验证 C# 语法和源代码结构约束，不会启动 Unity Editor。它不能证明 FBX 实际导入成功、Avatar/NavMesh 生成成功、Play Mode 没有运行时错误，也不能证明 APK 可以安装或 OnePlus 13 性能达标。上述事项必须在真实 Unity Editor 与 Android 设备上完成并记录结果。

## 无需本地电脑的云端构建

仓库现已加入 `.github/workflows/unity-android-cloud-build.yml`：

- Blender 资源生成工作流成功后，自动下载资源包到 `Assets/Generated/`。
- GameCI 在 GitHub Runner 中启动 Unity 6000.0.33f1。
- Unity Editor 自动导入模型与贴图，生成角色 Prefab、九区场景和 NavMesh。
- 运行 `MetroPoliceCloudBuildPipeline.BuildAndroidFromGeneratedAssets`，验证产物后构建 ARM64 APK。
- APK 作为 `METRO-POLICE-Android-ARM64` Artifact 上传，可直接用手机从 GitHub Actions 下载。

### 一次性授权要求

GitHub 仓库需要在 Settings → Secrets and variables → Actions 中设置：

- `UNITY_LICENSE`：Unity Personal/Professional 的授权文件内容。
- `UNITY_EMAIL`：Unity 账户邮箱。
- `UNITY_PASSWORD`：Unity 账户密码。

不要把密码或授权文件提交到 Git 仓库或发送到聊天。没有这些 Secrets 时，云端工作流会在 Unity 启动前明确停止；这不是构建成功。

Unity Personal 授权文件目前需要按 GameCI 官方授权流程准备。无需在本地安装 Unity 或打开 Unity Editor，但授权本身仍需由账户持有人完成一次性确认。
