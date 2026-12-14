allprojects {
    repositories {
        google()
        mavenCentral()
    }
}

val newBuildDir: Directory =
    rootProject.layout.buildDirectory
        .dir("../../build")
        .get()
rootProject.layout.buildDirectory.value(newBuildDir)

subprojects {
    val newSubprojectBuildDir: Directory = newBuildDir.dir(project.name)
    project.layout.buildDirectory.value(newSubprojectBuildDir)
}
subprojects {
    if (name != "app") {
        afterEvaluate {
            val lib = extensions.findByType(com.android.build.api.dsl.LibraryExtension::class.java)
            val app = rootProject.project(":app").extensions.findByType(com.android.build.api.dsl.ApplicationExtension::class.java)
            val targetCompileSdk = app?.compileSdk ?: 36
            if (lib != null && (lib.compileSdk ?: 0) < targetCompileSdk) {
                lib.compileSdk = targetCompileSdk
            }
        }
    }
}
subprojects {
    project.evaluationDependsOn(":app")
}

tasks.register<Delete>("clean") {
    delete(rootProject.layout.buildDirectory)
}
