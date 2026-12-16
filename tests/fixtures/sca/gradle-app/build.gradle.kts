plugins {
    java
}

dependencyLocking {
    lockAllConfigurations()
}

dependencies {
    implementation("com.google.guava:guava:31.1-jre")
    implementation("org.apache.logging.log4j:log4j-core:2.14.1")
    runtimeOnly("org.springframework:spring-beans:5.3.18")
}
