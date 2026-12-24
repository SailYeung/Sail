# 弹弹星球：萌鸟反击战

原创卡通弹弓物理闯关游戏 Android 起步工程。

## 当前版本：V3 星核 Boss 与成长系统
- 触屏拖动瞄准、松开发射，支持连续多发
- 8 个主题关卡、星球地图与本地解锁/星级存档
- 红、蓝、金、紫四类萌鸟：蓝鸟分裂、金鸟冲刺、紫鸟磁力脉冲
- 木头、玻璃、石块拥有不同耐久度，受击后可摇晃、旋转、下落和碎裂
- 第 8 关加入星核 Boss，带独立生命条与高额奖励
- 击碎建筑、击败果冻怪和 Boss 可获得金币
- 星际补给站：消耗金币永久强化弹弓威力
- Web Audio 程序化发射、碰撞和奖励音效
- 金币、升级、星级与关卡进度使用本地存档

## 浏览器试玩
直接打开 `www/index.html`。推荐在手机浏览器横屏体验。

## 构建 Android APK
需要 Node.js、Android Studio、Android SDK 和 JDK 17。

```bash
npm install
npx cap add android
npx cap sync android
npx cap open android
```

在 Android Studio 中等待 Gradle 同步，然后选择 **Build > Build Bundle(s) / APK(s) > Build APK(s)**。Debug APK 通常位于 `android/app/build/outputs/apk/debug/app-debug.apk`。

仓库配置了 GitHub Actions 工作流：进入 Actions 页面运行 **Build Android APK**，成功后从构建任务的 Artifacts 下载 Debug APK。

## 当前阶段
这是持续开发中的可玩原型，不是已签名发布的 APK。物理系统为轻量自研实现，碰撞与堆叠仍有简化；后续需要真机测试、完善关卡平衡、音画资源和发布签名。
