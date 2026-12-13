# Keep Flutter & biometric classes intact during R8 shrinking/obfuscation
-keep class io.flutter.app.** { *; }
-keep class io.flutter.plugin.** { *; }
-keep class io.flutter.util.** { *; }
-keep class io.flutter.view.** { *; }
-keep class io.flutter.** { *; }
-keep class androidx.biometric.** { *; }

# Flutter embedding optional Play Core deferred-component references
-dontwarn com.google.android.play.core.**
