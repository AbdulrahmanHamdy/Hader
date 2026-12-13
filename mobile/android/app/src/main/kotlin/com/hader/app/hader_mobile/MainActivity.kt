package com.hader.app.hader_mobile

import android.os.Build
import android.security.keystore.KeyGenParameterSpec
import android.security.keystore.KeyPermanentlyInvalidatedException
import android.security.keystore.KeyProperties
import android.util.Base64
import androidx.biometric.BiometricManager
import androidx.biometric.BiometricPrompt
import androidx.core.content.ContextCompat
import io.flutter.embedding.android.FlutterFragmentActivity
import io.flutter.embedding.engine.FlutterEngine
import io.flutter.plugin.common.MethodCall
import io.flutter.plugin.common.MethodChannel
import java.security.KeyPairGenerator
import java.security.KeyStore
import java.security.PrivateKey
import java.security.Signature
import java.security.spec.ECGenParameterSpec

class MainActivity : FlutterFragmentActivity() {
    companion object {
        private const val CHANNEL = "com.hader.app/biometric_crypto"
        private const val ANDROID_KEYSTORE = "AndroidKeyStore"
    }

    private var activeResult: MethodChannel.Result? = null

    override fun configureFlutterEngine(flutterEngine: FlutterEngine) {
        super.configureFlutterEngine(flutterEngine)

        MethodChannel(flutterEngine.dartExecutor.binaryMessenger, CHANNEL)
            .setMethodCallHandler { call, result ->
                when (call.method) {
                    "checkAvailability" -> handleCheckAvailability(result)
                    "hasKey" -> handleHasKey(call, result)
                    "deleteKey" -> handleDeleteKey(call, result)
                    "generateKeyPair" -> handleGenerateKeyPair(call, result)
                    "signChallenge" -> handleSignChallenge(call, result)
                    else -> result.notImplemented()
                }
            }
    }

    private fun handleCheckAvailability(result: MethodChannel.Result) {
        val manager = BiometricManager.from(this)
        val status = when (manager.canAuthenticate(BiometricManager.Authenticators.BIOMETRIC_STRONG)) {
            BiometricManager.BIOMETRIC_SUCCESS -> "AVAILABLE"
            BiometricManager.BIOMETRIC_ERROR_NO_HARDWARE,
            BiometricManager.BIOMETRIC_ERROR_HW_UNAVAILABLE -> "NO_HARDWARE"
            BiometricManager.BIOMETRIC_ERROR_NONE_ENROLLED -> "NONE_ENROLLED"
            else -> "UNAVAILABLE"
        }
        result.success(status)
    }

    private fun handleHasKey(call: MethodCall, result: MethodChannel.Result) {
        val alias = call.argument<String>("alias")
        if (alias.isNullOrBlank()) {
            result.error("INVALID_ARGS", "Key alias is required.", null)
            return
        }

        try {
            val ks = KeyStore.getInstance(ANDROID_KEYSTORE).apply { load(null) }
            result.success(ks.containsAlias(alias))
        } catch (e: Exception) {
            result.error("KEYSTORE_ERROR", e.message, null)
        }
    }

    private fun handleDeleteKey(call: MethodCall, result: MethodChannel.Result) {
        val alias = call.argument<String>("alias")
        if (alias.isNullOrBlank()) {
            result.error("INVALID_ARGS", "Key alias is required.", null)
            return
        }

        try {
            deleteKeyInternal(alias)
            result.success(true)
        } catch (e: Exception) {
            result.error("KEYSTORE_ERROR", e.message, null)
        }
    }

    private fun handleGenerateKeyPair(call: MethodCall, result: MethodChannel.Result) {
        val alias = call.argument<String>("alias")
        if (alias.isNullOrBlank()) {
            result.error("INVALID_ARGS", "Key alias is required.", null)
            return
        }

        try {
            deleteKeyInternal(alias)

            val generator = KeyPairGenerator.getInstance(KeyProperties.KEY_ALGORITHM_EC, ANDROID_KEYSTORE)
            val specBuilder = KeyGenParameterSpec.Builder(alias, KeyProperties.PURPOSE_SIGN)
                .setAlgorithmParameterSpec(ECGenParameterSpec("secp256r1"))
                .setDigests(KeyProperties.DIGEST_SHA256)
                .setUserAuthenticationRequired(true)
                .setInvalidatedByBiometricEnrollment(true)

            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.R) {
                specBuilder.setUserAuthenticationParameters(0, KeyProperties.AUTH_BIOMETRIC_STRONG)
            } else {
                @Suppress("DEPRECATION")
                specBuilder.setUserAuthenticationValidityDurationSeconds(-1)
            }

            generator.initialize(specBuilder.build())
            val keyPair = generator.generateKeyPair()
            val spkiBase64 = Base64.encodeToString(keyPair.public.encoded, Base64.NO_WRAP)
            result.success(spkiBase64)
        } catch (e: Exception) {
            result.error("KEY_GENERATION_FAILED", e.message ?: "Failed to generate hardware key.", null)
        }
    }

    private fun handleSignChallenge(call: MethodCall, result: MethodChannel.Result) {
        if (activeResult != null) {
            result.error("BIOMETRIC_BUSY", "Another biometric prompt is already in progress.", null)
            return
        }

        val alias = call.argument<String>("alias")
        val nonce = call.argument<String>("nonce")
        val promptTitle = call.argument<String>("promptTitle") ?: "Biometric Verification"
        val promptSubtitle = call.argument<String>("promptSubtitle") ?: "Confirm your identity"
        val cancelLabel = call.argument<String>("cancelLabel") ?: "Cancel"

        if (alias.isNullOrBlank() || nonce.isNullOrBlank()) {
            result.error("INVALID_ARGS", "Alias and nonce are required.", null)
            return
        }

        val signature: Signature
        try {
            val ks = KeyStore.getInstance(ANDROID_KEYSTORE).apply { load(null) }
            val privateKey = ks.getKey(alias, null) as? PrivateKey
            if (privateKey == null) {
                result.error("KEY_NOT_FOUND", "No hardware key found for alias.", null)
                return
            }

            signature = Signature.getInstance("SHA256withECDSA")
            signature.initSign(privateKey)
        } catch (_: KeyPermanentlyInvalidatedException) {
            deleteKeyInternal(alias)
            result.error(
                "BIOMETRIC_KEY_INVALIDATED",
                "Enrolled biometrics changed; key has been invalidated.",
                null
            )
            return
        } catch (e: Exception) {
            result.error("KEYSTORE_ERROR", e.message ?: "Failed to initialize signing key.", null)
            return
        }

        activeResult = result
        val executor = ContextCompat.getMainExecutor(this)
        val prompt = BiometricPrompt(
            this,
            executor,
            object : BiometricPrompt.AuthenticationCallback() {
                override fun onAuthenticationSucceeded(authResult: BiometricPrompt.AuthenticationResult) {
                    val pending = activeResult ?: return
                    activeResult = null
                    try {
                        val cryptoSignature = authResult.cryptoObject?.signature
                            ?: throw IllegalStateException("Missing CryptoObject signature.")
                        cryptoSignature.update(nonce.toByteArray(Charsets.UTF_8))
                        val signedBytes = cryptoSignature.sign()
                        pending.success(Base64.encodeToString(signedBytes, Base64.NO_WRAP))
                    } catch (_: KeyPermanentlyInvalidatedException) {
                        deleteKeyInternal(alias)
                        pending.error("BIOMETRIC_KEY_INVALIDATED", "Enrolled biometrics changed.", null)
                    } catch (e: Exception) {
                        pending.error("SIGNING_FAILED", e.message ?: "Signing failed.", null)
                    }
                }

                override fun onAuthenticationError(errorCode: Int, errString: CharSequence) {
                    val pending = activeResult ?: return
                    activeResult = null
                    val code = when (errorCode) {
                        BiometricPrompt.ERROR_USER_CANCELED,
                        BiometricPrompt.ERROR_NEGATIVE_BUTTON,
                        BiometricPrompt.ERROR_CANCELED -> "BIOMETRIC_CANCELLED"
                        BiometricPrompt.ERROR_LOCKOUT,
                        BiometricPrompt.ERROR_LOCKOUT_PERMANENT -> "BIOMETRIC_LOCKOUT"
                        else -> "BIOMETRIC_FAILED"
                    }
                    pending.error(code, errString.toString(), null)
                }

                override fun onAuthenticationFailed() {
                    // System prompt remains visible for retry until lockout or cancel.
                }
            }
        )

        val promptInfo = BiometricPrompt.PromptInfo.Builder()
            .setTitle(promptTitle)
            .setSubtitle(promptSubtitle)
            .setNegativeButtonText(cancelLabel)
            .setAllowedAuthenticators(BiometricManager.Authenticators.BIOMETRIC_STRONG)
            .build()

        prompt.authenticate(promptInfo, BiometricPrompt.CryptoObject(signature))
    }

    private fun deleteKeyInternal(alias: String) {
        val ks = KeyStore.getInstance(ANDROID_KEYSTORE).apply { load(null) }
        if (ks.containsAlias(alias)) {
            ks.deleteEntry(alias)
        }
    }
}
