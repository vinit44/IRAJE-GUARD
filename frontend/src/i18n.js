import i18n from "i18next";
import { initReactI18next } from "react-i18next";

const resources = {
  en: {
    translation: {
      overview: "Security Overview",
      sessions: "Privileged Sessions",
      commands: "Command Logs",
      alerts: "Risk Alerts",
      audit: "Audit Trail",
      identity: "My Identity",

      login: "Sign In",
      logout: "Sign Out",
      username: "Username",
      password: "Password",

      activeSessions: "Active Sessions",
      highRisk: "High-Risk Alerts",
      analyzed: "Commands Analyzed",
      auditEvents: "Audit Events",
      mySessions: "My Sessions",

      newSession: "Request JIT Access",
      target: "Target Server",
      reason: "Justification",
      start: "Start Session",
      terminate: "Terminate",

      selectTarget: "Select Target Server",
      selectSession: "Select Active Session",

      terminal: "Simulated Command Terminal",
      analyze: "Analyze Command",
      simulation:
        "Commands are analyzed as text and never executed.",

      risk: "Risk Score",
      distribution: "Command Risk Distribution",
      explanation: "Explainable Risk Assessment",

      Low: "Low",
      Medium: "Medium",
      High: "High",

      Active: "Active",
      Expired: "Expired",
      Terminated: "Terminated",

      Connected: "Live Connection",
      Disconnected: "Disconnected",
      Reconnecting: "Connecting",

      user: "User",
      role: "Role",
      status: "Status",
      action: "Action",
      command: "Command",
      session: "Session",
      actor: "Actor",
      time: "Timestamp",
      expiry: "Expires At",
      actions: "Actions",
      system: "System",

      refresh: "Refresh",
      loading: "Loading...",
      empty: "No records available",
      latest: "Recent Activity",
      directory: "Directory Identity",
      dn: "Distinguished Name",
      inspect: "Inspect",
      close: "Close",
      welcome: "Welcome",

      noActive: "No active sessions available",
      confirmTerminate: "Terminate this session?",
      sessionStarted: "Session created successfully.",
      sessionTerminated: "Session terminated successfully.",
      commandAnalyzed: "Command analyzed successfully.",
      testRbac: "Verify Administrator Restriction",
      rbacAllowed: "Administrator access granted.",

      securityCenter: "Security Operations Center",
      loginSubtitle: "Secure access to the privileged operations center.",
      demo: "Independent educational prototype",
    },
  },

  hi: {
    translation: {
      overview: "सुरक्षा अवलोकन",
      sessions: "विशेषाधिकार सत्र",
      commands: "कमांड लॉग",
      alerts: "जोखिम अलर्ट",
      audit: "ऑडिट इतिहास",
      identity: "मेरी पहचान",

      login: "लॉगिन करें",
      logout: "लॉगआउट",
      username: "उपयोगकर्ता नाम",
      password: "पासवर्ड",

      activeSessions: "सक्रिय सत्र",
      highRisk: "उच्च जोखिम अलर्ट",
      analyzed: "विश्लेषित कमांड",
      auditEvents: "ऑडिट घटनाएँ",
      mySessions: "मेरे सत्र",

      newSession: "JIT एक्सेस अनुरोध",
      target: "लक्ष्य सर्वर",
      reason: "कारण",
      start: "सत्र शुरू करें",
      terminate: "सत्र समाप्त करें",

      selectTarget: "सर्वर चुनें",
      selectSession: "सक्रिय सत्र चुनें",

      terminal: "सिम्युलेटेड कमांड टर्मिनल",
      analyze: "कमांड विश्लेषण करें",
      simulation: "कमांड केवल विश्लेषण के लिए हैं।",

      risk: "जोखिम स्कोर",
      distribution: "जोखिम वितरण",
      explanation: "व्याख्यात्मक जोखिम विश्लेषण",

      Low: "कम",
      Medium: "मध्यम",
      High: "उच्च",

      Active: "सक्रिय",
      Expired: "समय समाप्त",
      Terminated: "समाप्त",

      Connected: "लाइव कनेक्शन",
      Disconnected: "कनेक्शन बंद",
      Reconnecting: "कनेक्ट हो रहा है",

      user: "उपयोगकर्ता",
      role: "भूमिका",
      status: "स्थिति",
      action: "कार्रवाई",
      command: "कमांड",
      session: "सत्र",
      actor: "कर्ता",
      time: "समय",
      expiry: "समाप्ति समय",
      actions: "कार्रवाई",
      system: "सिस्टम",

      refresh: "रिफ्रेश",
      loading: "लोड हो रहा है...",
      empty: "कोई रिकॉर्ड उपलब्ध नहीं है",
      latest: "हाल की गतिविधि",
      directory: "डायरेक्टरी पहचान",
      dn: "विशिष्ट नाम",
      inspect: "विवरण देखें",
      close: "बंद करें",
      welcome: "स्वागत है",

      noActive: "कोई सक्रिय सत्र नहीं है",
      confirmTerminate: "यह सत्र समाप्त करें?",
      sessionStarted: "सत्र बनाया गया।",
      sessionTerminated: "सत्र समाप्त हो गया।",
      commandAnalyzed: "कमांड विश्लेषण सफल।",
      testRbac: "प्रशासक अनुमति की जाँच करें",
      rbacAllowed: "प्रशासक अनुमति प्राप्त हुई।",

      securityCenter: "सुरक्षा संचालन केंद्र",
      loginSubtitle: "संचालन केंद्र में सुरक्षित प्रवेश।",
      demo: "स्वतंत्र शैक्षणिक प्रोटोटाइप",
    },
  },

  mr: {
    translation: {
      overview: "सुरक्षा आढावा",
      sessions: "विशेषाधिकार सत्रे",
      commands: "कमांड नोंदी",
      alerts: "जोखीम सूचना",
      audit: "ऑडिट इतिहास",
      identity: "माझी ओळख",

      login: "लॉगिन करा",
      logout: "लॉगआउट",
      username: "वापरकर्ता नाव",
      password: "पासवर्ड",

      activeSessions: "सक्रिय सत्रे",
      highRisk: "उच्च जोखीम सूचना",
      analyzed: "विश्लेषित कमांड",
      auditEvents: "ऑडिट नोंदी",
      mySessions: "माझी सत्रे",

      newSession: "JIT प्रवेश विनंती",
      target: "लक्ष्य सर्व्हर",
      reason: "कारण",
      start: "सत्र सुरू करा",
      terminate: "सत्र बंद करा",

      selectTarget: "सर्व्हर निवडा",
      selectSession: "सक्रिय सत्र निवडा",

      terminal: "सिम्युलेटेड कमांड टर्मिनल",
      analyze: "कमांडचे विश्लेषण करा",
      simulation: "कमांड प्रत्यक्ष चालवल्या जात नाहीत.",

      risk: "जोखीम गुण",
      distribution: "जोखीम वितरण",
      explanation: "स्पष्टीकरणात्मक जोखीम विश्लेषण",

      Low: "कमी",
      Medium: "मध्यम",
      High: "उच्च",

      Active: "सक्रिय",
      Expired: "मुदत संपली",
      Terminated: "बंद",

      Connected: "थेट कनेक्शन",
      Disconnected: "कनेक्शन बंद",
      Reconnecting: "पुन्हा जोडत आहे",

      user: "वापरकर्ता",
      role: "भूमिका",
      status: "स्थिती",
      action: "कृती",
      command: "कमांड",
      session: "सत्र",
      actor: "कर्ता",
      time: "वेळ",
      expiry: "समाप्ती वेळ",
      actions: "कृती",
      system: "प्रणाली",

      refresh: "रिफ्रेश",
      loading: "लोड होत आहे...",
      empty: "कोणत्याही नोंदी उपलब्ध नाहीत",
      latest: "अलीकडील गतिविधी",
      directory: "डायरेक्टरी ओळख",
      dn: "विशिष्ट नाव",
      inspect: "तपशील पहा",
      close: "बंद करा",
      welcome: "स्वागत आहे",

      noActive: "सक्रिय सत्रे उपलब्ध नाहीत",
      confirmTerminate: "हे सत्र बंद करायचे?",
      sessionStarted: "सत्र यशस्वीपणे तयार झाले.",
      sessionTerminated: "सत्र बंद झाले.",
      commandAnalyzed: "कमांडचे विश्लेषण यशस्वी.",
      testRbac: "प्रशासक परवानगी तपासा",
      rbacAllowed: "प्रशासक प्रवेश मंजूर.",

      securityCenter: "सुरक्षा संचालन केंद्र",
      loginSubtitle: "संचालन केंद्रामध्ये सुरक्षित प्रवेश.",
      demo: "स्वतंत्र शैक्षणिक प्रोटोटाइप",
    },
  },
};

const savedLanguage =
  localStorage.getItem("pam_language") || "en";

i18n.use(initReactI18next).init({
  resources,

  lng: ["en", "hi", "mr"].includes(savedLanguage)
    ? savedLanguage
    : "en",

  fallbackLng: "en",

  interpolation: {
    escapeValue: false,
  },
});

i18n.on("languageChanged", (language) => {
  localStorage.setItem("pam_language", language);
  document.documentElement.lang = language;
});

document.documentElement.lang = i18n.language;

export default i18n;