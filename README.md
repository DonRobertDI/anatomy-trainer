# 🫀 Anatomy Trainer

**Marker-Based Augmented Reality Anatomy Learning System for Nursing Students**

![Unity](https://img.shields.io/badge/Unity-000000?style=for-the-badge&logo=unity&logoColor=white)
![React](https://img.shields.io/badge/React-20232A?style=for-the-badge&logo=react&logoColor=61DAFB)
![TypeScript](https://img.shields.io/badge/TypeScript-3178C6?style=for-the-badge&logo=typescript&logoColor=white)
![Firebase](https://img.shields.io/badge/Firebase-FFCA28?style=for-the-badge&logo=firebase&logoColor=black)
![Vuforia](https://img.shields.io/badge/Vuforia-Augmented%20Reality-blue?style=for-the-badge)

Anatomy Trainer is a full-stack educational platform developed as a capstone thesis project. It combines a Unity-based Android application with a React web application to provide an interactive anatomy learning experience through Augmented Reality (AR).

Students can scan image markers to visualize 3D anatomical models, study different body systems, answer quizzes, and track their learning progress. Instructors can manage educational content, quizzes, and monitor student performance through a web dashboard.

---

## 📖 Overview

This project aims to improve anatomy education by integrating Augmented Reality into the learning process. Instead of relying solely on traditional textbooks and static images, students can interact with realistic 3D anatomical structures using their mobile devices.

The system consists of two applications:

- 📱 **Unity Mobile Application** for students
- 🌐 **React Instructor Dashboard** for instructors

Both applications are integrated using Firebase Authentication and Cloud Firestore.

---

# ✨ Features

## 📱 Mobile Application

- User Authentication
- Marker-Based Augmented Reality
- Interactive 3D Anatomy Models
- Anatomy Study Modules
- Quiz System
- Student Progress Tracking
- AI Chat Assistant
- Firebase Integration

---

## 🌐 Instructor Dashboard

- Instructor Authentication
- Student Management
- Quiz Management
- Learning Material Management
- Student Performance Monitoring
- Dashboard Analytics

---

# 🛠 Tech Stack

### Mobile Application

- Unity
- C#
- Vuforia Engine
- Firebase Authentication
- Cloud Firestore

### Web Application

- React
- TypeScript
- Vite
- Tailwind CSS
- Firebase
- Google GenAI SDK

---

# 🏗 System Architecture

```text
                Firebase Authentication
                        │
                        │
        ┌───────────────┴───────────────┐
        │                               │
 Unity Mobile App              React Web Dashboard
        │                               │
        └───────────────┬───────────────┘
                        │
                 Cloud Firestore
```

---

# 📂 Project Structure

```text
Anatomy-Trainer
│
├── mobile-app
│   └── AnatomyTrainerAR
│
└── web
    └── instructor-web
```

---

# 📸 Screenshots

## Mobile Application

### Login

![Login](images/login.jpg)

### Sign Up

![Sign Up](images/sign-up.jpg)

### Main Menu

![Menu](images/menu-marker.jpg)

### Study Module

![Study Module](images/study-module.jpg)

### Study Module Sections

![Study Module Section](images/study-module-section.jpg)

### Study Module Actions

![Study Module Action](images/study-module-section-action-button.jpg)

### Augmented Reality

#### Heart Visualization

![AR Heart](images/augmented-heart.jpg)

#### Heart Information

![AR Heart Info](images/augmented-heart-with-info.jpg)

#### Dissected Heart

![Dissected Heart](images/dissected-heart.jpg)

### Quiz

#### Multiple Choice Interface

![MCQ](images/mcq-interface.jpg)

#### Post Quiz

![Post Quiz](images/post-quiz.jpg)

### Progress Tracking

![Progress](images/progress-interface.jpg)

### Settings

![Settings](images/settings.jpg)

### Joined Class

![Joined Class](images/joined-class.jpg)

### AI Assistant

#### Assistant Interface

![Assistant](images/assistant-interface.jpg)

#### Assistant Sidebar

![Assistant Sidebar](images/assistant-sidebar.jpg)

---

## Instructor Dashboard

### Dashboard

![Dashboard](images/dashboard.jpg)

### Web Dashboard

![Web Dashboard](images/web-dashboard.png)

### Quiz Management

![Quizzes](images/quizzes.jpg)

---

# 🚀 Getting Started

## Mobile Application

1. Clone the repository.
2. Open the Unity project located in:

```
mobile-app/AnatomyTrainerAR
```

3. Configure Firebase.
4. Build and run using Unity.

---

## Web Application

Navigate to:

```
web/instructor-web
```

Install dependencies:

```bash
npm install
```

Run the development server:

```bash
npm run dev
```

---

# 🔐 Authentication

The system uses Firebase Authentication for secure login and Cloud Firestore for user profile management and role-based access control.

---

# 📚 Academic Information

**Project Type**

Thesis

**Thesis Title**

Anatomy Trainer: A Marker-Based Augmented Reality Anatomical Learning Aid for Nursing Students

---

# 👨‍💻 Author

**Don Robert Dimasayao**
**Neirah Citra**
**Monvie Prience Palma**

Bachelor of Science in Computer Science

---

# 📄 License

This repository is intended for educational and portfolio purposes.
