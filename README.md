# 弹弹星球：萌鸟反击战

原创卡通弹弓物理闯关游戏的 Android 起步工程。

## 当前原型
- 触屏拖动瞄准、松开发射
- 主题星球关卡地图与本地解锁
- 萌鸟、果冻怪、木块和玻璃障碍
- 基础重力、碰撞、计分与胜利/失败反馈
- Web Audio 生成基础发射音效

## 浏览器试玩
打开 `www/index.html`。

## 构建 Android APK
需要 Node.js、Android Studio、Android SDK 和 JDK 17。

```bash
npm install
npx cap add android
npx cap sync android
npx cap open android
```

在 Android Studio 中等待 Gradle 同步，然后选择 **Build > Build Bundle(s) / APK(s) > Build APK(s)**。Debug APK 通常位于 `android/app/build/outputs/apk/debug/app-debug.apk`。

## 当前阶段
这是第一版可玩原型，不是已签名发布的 APK。物理逻辑为轻量自研实现；后续可升级为 Box2D/Matter.js，补充关卡编辑器、角色技能、Boss、正式动画、美术和音乐。
