# 弹弹星球：萌鸟反击战

原创卡通弹弓物理闯关游戏 Android 起步工程。

## 当前版本：V2 物理玩法升级
- 触屏拖动瞄准、松开发射，支持连续多发
- 8 个主题关卡、星球地图与本地解锁/星级存档
- 红、蓝、金、紫四类萌鸟外观与技能：蓝鸟分裂、金鸟冲刺、紫鸟磁力脉冲
- 木头、玻璃、石块拥有不同耐久度
- 受击建筑可获得冲量，产生重力下落、倾倒、旋转和碎裂效果
- 果冻怪可受击、击退和消灭
- Web Audio 程序化发射/碰撞音效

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

## 当前阶段与后续
这是持续开发中的可玩原型，不是已签名发布的 APK。当前物理系统是轻量自研实现，碰撞和建筑堆叠仍有简化；下一阶段建议加入稳定的刚体物理引擎、关卡编辑数据、Boss 战、正式动画/音乐、设置菜单和真机性能测试。
