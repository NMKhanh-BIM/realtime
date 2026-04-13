import React, { useState, useCallback, useRef, useEffect } from 'react';
import { TouchableOpacity, StyleSheet, Animated, Platform, Alert } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { Colors } from '../lib/constants';

// We conditionally import expo-speech-recognition since it requires a dev build
let ExpoSpeechRecognition: any = null;
try {
  ExpoSpeechRecognition = require('expo-speech-recognition');
} catch {
  // Not available (e.g. Expo Go)
}

// Web Speech API support
const isWebPlatform = Platform.OS === 'web';
const hasWebSpeechAPI = isWebPlatform && typeof window !== 'undefined' && 
  ('webkitSpeechRecognition' in window || 'SpeechRecognition' in window);

interface VoiceButtonProps {
  onResult: (transcript: string) => void;
}

export default function VoiceButton({ onResult }: VoiceButtonProps) {
  const [isListening, setIsListening] = useState(false);
  const pulseAnim = useRef(new Animated.Value(1)).current;
  const pulseAnimationRef = useRef<Animated.CompositeAnimation | null>(null);
  // Lưu instance đang chạy để có thể dừng
  const webRecognitionRef = useRef<any>(null);
  // Ref để callback luôn dùng onResult mới nhất (tránh stale closure)
  const onResultRef = useRef(onResult);
  useEffect(() => { onResultRef.current = onResult; }, [onResult]);

  const startPulse = useCallback(() => {
    pulseAnimationRef.current = Animated.loop(
      Animated.sequence([
        Animated.timing(pulseAnim, {
          toValue: 1.3,
          duration: 600,
          useNativeDriver: true,
        }),
        Animated.timing(pulseAnim, {
          toValue: 1,
          duration: 600,
          useNativeDriver: true,
        }),
      ])
    );
    pulseAnimationRef.current.start();
  }, [pulseAnim]);

  const stopPulse = useCallback(() => {
    if (pulseAnimationRef.current) {
      pulseAnimationRef.current.stop();
    }
    pulseAnim.setValue(1);
  }, [pulseAnim]);

  // Cleanup khi unmount
  useEffect(() => {
    return () => {
      try { webRecognitionRef.current?.stop(); } catch { /* ignore */ }
    };
  }, []);

  /**
   * Tạo Web Speech Recognition instance mới mỗi lần bấm.
   * Lý do: Chrome kết nối lại Google server mỗi lần → tránh lỗi stale session.
   * Retry 1 lần khi gặp lỗi network.
   */
  const startWebRecognition = useCallback((isRetry = false) => {
    const SpeechRecognition =
      (window as any).webkitSpeechRecognition || (window as any).SpeechRecognition;
    const recognition = new SpeechRecognition();
    recognition.lang = 'vi-VN';
    recognition.interimResults = false;
    recognition.maxAlternatives = 1;
    recognition.continuous = false;

    recognition.onresult = (event: any) => {
      const transcript = event.results[0]?.[0]?.transcript || '';
      if (transcript) onResultRef.current(transcript);
    };

    recognition.onend = () => {
      webRecognitionRef.current = null;
      setIsListening(false);
      stopPulse();
    };

    recognition.onerror = (event: any) => {
      console.error('Web speech recognition error:', event.error);
      webRecognitionRef.current = null;

      if (event.error === 'network' && !isRetry) {
        // Lỗi network: thử lại 1 lần sau 800ms (Chrome cần thời gian reconnect)
        console.warn('Voice: network error, retrying once...');
        setTimeout(() => startWebRecognition(true), 800);
        return;
      }

      setIsListening(false);
      stopPulse();

      if (event.error === 'network') {
        Alert.alert(
          'Lỗi kết nối',
          'Voice input cần kết nối internet để xử lý (Chrome gửi audio lên Google server).\n\nKiểm tra mạng và thử lại.',
          [{ text: 'OK' }]
        );
      } else if (event.error !== 'no-speech' && event.error !== 'aborted') {
        Alert.alert('Lỗi', `Không thể nhận diện giọng nói (${event.error}).`);
      }
    };

    webRecognitionRef.current = recognition;
    try {
      recognition.start();
    } catch (err) {
      console.error('Web speech start error:', err);
      webRecognitionRef.current = null;
      setIsListening(false);
      stopPulse();
    }
  }, [stopPulse]);

  // Set up native expo-speech-recognition listeners
  useEffect(() => {
    if (!ExpoSpeechRecognition || isWebPlatform) return;

    const resultListener = ExpoSpeechRecognition.addListener('result', (event: any) => {
      if (event.results && event.results.length > 0) {
        const transcript = event.results[0]?.transcript || '';
        if (transcript) {
          onResult(transcript);
        }
      }
    });

    const endListener = ExpoSpeechRecognition.addListener('end', () => {
      setIsListening(false);
      stopPulse();
    });

    const errorListener = ExpoSpeechRecognition.addListener('error', (event: any) => {
      console.error('Speech recognition error:', event.error);
      setIsListening(false);
      stopPulse();
      if (event.error !== 'no-speech') {
        Alert.alert('Lỗi', 'Không thể nhận diện giọng nói. Vui lòng thử lại.');
      }
    });

    return () => {
      resultListener?.remove();
      endListener?.remove();
      errorListener?.remove();
    };
  }, [onResult, stopPulse]);

  const handlePress = useCallback(async () => {
    // Web Speech API handling
    if (isWebPlatform) {
      if (!hasWebSpeechAPI) {
        Alert.alert(
          'Không hỗ trợ',
          'Trình duyệt của bạn không hỗ trợ Web Speech API.\nVui lòng sử dụng Chrome, Edge, hoặc Safari.',
          [{ text: 'OK' }]
        );
        return;
      }

      if (isListening) {
        // Stop listening
        try {
          webRecognitionRef.current?.stop();
        } catch (err) {
          console.error('Error stopping web recognition:', err);
        }
        setIsListening(false);
        stopPulse();
        return;
      }

      // Start listening on web — tạo instance mới, không dùng .start() trên ref cũ
      setIsListening(true);
      startPulse();
      startWebRecognition(false);
      return;
    }

    // Native (Expo) handling
    if (!ExpoSpeechRecognition) {
      Alert.alert(
        'Không khả dụng',
        'Voice input cần Development Build.\nChạy: npx expo run:android hoặc npx expo run:ios',
        [{ text: 'OK' }]
      );
      return;
    }

    if (isListening) {
      // Stop listening
      try {
        await ExpoSpeechRecognition.stop();
      } catch (err) {
        console.error('Error stopping recognition:', err);
      }
      setIsListening(false);
      stopPulse();
      return;
    }

    // Request permission
    try {
      const { granted } = await ExpoSpeechRecognition.requestPermissionsAsync();
      if (!granted) {
        Alert.alert('Quyền truy cập', 'Cần quyền microphone để sử dụng voice input.');
        return;
      }
    } catch (err) {
      console.error('Permission error:', err);
      Alert.alert('Lỗi', 'Không thể yêu cầu quyền microphone.');
      return;
    }

    // Start listening
    setIsListening(true);
    startPulse();

    try {
      await ExpoSpeechRecognition.start({
        lang: 'vi-VN', // Vietnamese
        interimResults: false,
        maxAlternatives: 1,
        continuous: false,
      });
    } catch (err) {
      console.error('Speech recognition start error:', err);
      setIsListening(false);
      stopPulse();
      Alert.alert('Lỗi', 'Không thể khởi động nhận diện giọng nói.');
    }
  }, [isListening, startPulse, stopPulse]);

  return (
    <Animated.View style={{ transform: [{ scale: pulseAnim }] }}>
      <TouchableOpacity
        style={[styles.btn, isListening && styles.btnActive]}
        onPress={handlePress}
        activeOpacity={0.7}
      >
        <Ionicons
          name={isListening ? 'mic' : 'mic-outline'}
          size={22}
          color={isListening ? '#fff' : Colors.textSecondary}
        />
      </TouchableOpacity>
    </Animated.View>
  );
}

const styles = StyleSheet.create({
  btn: {
    width: 36,
    height: 36,
    borderRadius: 18,
    backgroundColor: Colors.inputBg,
    justifyContent: 'center',
    alignItems: 'center',
    borderWidth: 1,
    borderColor: Colors.inputBorder,
  },
  btnActive: {
    backgroundColor: Colors.danger,
    borderColor: Colors.danger,
  },
});
