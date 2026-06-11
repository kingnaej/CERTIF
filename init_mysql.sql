-- Créer la base de données
CREATE DATABASE IF NOT EXISTS certificats CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;

USE certificats;

-- Table users
CREATE TABLE IF NOT EXISTS users (
    id INT AUTO_INCREMENT PRIMARY KEY,
    admin BOOLEAN DEFAULT 0,
    derniere_activite DATETIME
);

-- Table settings
CREATE TABLE IF NOT EXISTS settings (
    `key` VARCHAR(255) PRIMARY KEY,
    `value` TEXT
);

-- Table certificats_residence
CREATE TABLE IF NOT EXISTS certificats_residence (
    id INT AUTO_INCREMENT PRIMARY KEY,
    numero_enregistrement VARCHAR(50) UNIQUE,
    nieme_client VARCHAR(20),
    annee VARCHAR(4),
    date_fin_validite VARCHAR(10),
    nom_client VARCHAR(255),
    prenom_client VARCHAR(255),
    date_naissance VARCHAR(10),
    lieu_naissance VARCHAR(255),
    profession VARCHAR(255),
    domicile VARCHAR(255),
    nationalite VARCHAR(255),
    periode_residence VARCHAR(4),
    motif VARCHAR(255),
    date_emission VARCHAR(10),
    doc_path TEXT,
    pdf_path TEXT,
    modified BOOLEAN DEFAULT 0,
    date_heure_generation DATETIME,
    date_heure_modification DATETIME
);

-- Table certificats_vie_majeur
CREATE TABLE IF NOT EXISTS certificats_vie_majeur (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nom_client VARCHAR(255),
    prenom_client VARCHAR(255),
    date_naissance VARCHAR(10),
    lieu_naissance VARCHAR(255),
    nom_prenom_pere VARCHAR(255),
    nom_prenom_mere VARCHAR(255),
    profession VARCHAR(255),
    date_emission VARCHAR(10),
    doc_path TEXT,
    pdf_path TEXT,
    modified BOOLEAN DEFAULT 0,
    date_heure_generation DATETIME,
    date_heure_modification DATETIME
);

-- Table certificats_entretien
CREATE TABLE IF NOT EXISTS certificats_entretien (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nom_client VARCHAR(255),
    prenom_client VARCHAR(255),
    date_emission VARCHAR(10),
    nombre_enfants INT,
    enfants_json TEXT,
    doc_path TEXT,
    pdf_path TEXT,
    modified BOOLEAN DEFAULT 0,
    date_heure_generation DATETIME,
    date_heure_modification DATETIME
);

-- Table certificats_vie_mineur
CREATE TABLE IF NOT EXISTS certificats_vie_mineur (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nom_client VARCHAR(255),
    prenom_client VARCHAR(255),
    date_emission VARCHAR(10),
    nombre_enfants INT,
    enfants_json TEXT,
    doc_path TEXT,
    pdf_path TEXT,
    modified BOOLEAN DEFAULT 0,
    date_heure_generation DATETIME,
    date_heure_modification DATETIME
);

-- Table certificats_non_remariage
CREATE TABLE IF NOT EXISTS certificats_non_remariage (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nom_client VARCHAR(255),
    prenom_client VARCHAR(255),
    nom_prenom_temoin_1 VARCHAR(255),
    nom_prenom_temoin_2 VARCHAR(255),
    date_emission VARCHAR(10),
    doc_path TEXT,
    pdf_path TEXT,
    modified BOOLEAN DEFAULT 0,
    date_heure_generation DATETIME,
    date_heure_modification DATETIME
);

-- Table certificats_non_divorce
CREATE TABLE IF NOT EXISTS certificats_non_divorce (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nom_client VARCHAR(255),
    prenom_client VARCHAR(255),
    date_mariage VARCHAR(10),
    lieu_mariage VARCHAR(255),
    nom_prenom_personne_morte VARCHAR(255),
    jour_deces VARCHAR(10),
    lieu_deces VARCHAR(255),
    nom_prenom_temoin_1 VARCHAR(255),
    nom_prenom_temoin_2 VARCHAR(255),
    date_emission VARCHAR(10),
    doc_path TEXT,
    pdf_path TEXT,
    modified BOOLEAN DEFAULT 0,
    date_heure_generation DATETIME,
    date_heure_modification DATETIME
);

-- Créer un utilisateur MySQL pour l'application
CREATE USER IF NOT EXISTS 'certif_user'@'%' IDENTIFIED BY 'admin1234';
GRANT ALL PRIVILEGES ON certificats.* TO 'certif_user'@'%';
FLUSH PRIVILEGES;