CREATE TABLE `users` (
  `id_user` bigint(20) NOT NULL AUTO_INCREMENT,
  `user_login` varchar(120) NOT NULL,
  `user_name` varchar(255) NOT NULL,
  `user_password` varchar(255) NOT NULL,
  `user_role` varchar(20) NOT NULL,
  `active` tinyint(4) NOT NULL DEFAULT 1 CHECK (`active` in (0,1)),
  `failures` int(11) NOT NULL DEFAULT 0,
  `locked` varchar(40) NOT NULL DEFAULT '',
  PRIMARY KEY (`id_user`),
  UNIQUE KEY `login` (`user_login`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE `sessions` (
  `token` char(64) NOT NULL,
  `userID` bigint(20) NOT NULL,
  `expires` datetime NOT NULL,
  PRIMARY KEY (`token`),
  KEY `user_id` (`userID`),
  CONSTRAINT `sessions_ibfk_1` FOREIGN KEY (`userID`) REFERENCES `users` (`id_user`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE `sequences` (
  `seq_key` varchar(120) NOT NULL,
  `value` bigint(20) NOT NULL,
  PRIMARY KEY (`seq_key`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE `certificates` (
  `certif_id` bigint(20) NOT NULL AUTO_INCREMENT,
  `certif_kind` varchar(80) NOT NULL,
  `certif_name` varchar(255) NOT NULL,
  `certif_number` varchar(120) NOT NULL,
  `certif_version` int(11) NOT NULL,
  `certif_state` varchar(30) NOT NULL,
  `created` datetime NOT NULL DEFAULT current_timestamp(),
  `updated` datetime NOT NULL DEFAULT current_timestamp(),
  `created_by` bigint(20) NOT NULL,
  `data_certif` longtext NOT NULL,
  PRIMARY KEY (`certif_id`),
  UNIQUE KEY `number` (`certif_number`),
  KEY `ix_cert_kind` (`certif_kind`,`certif_state`,`certif_id`),
  KEY `created_by` (`created_by`),
  CONSTRAINT `certificates_ibfk_1` FOREIGN KEY (`created_by`) REFERENCES `users` (`id_user`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE `certificate_children` (
  `child_id` bigint(20) NOT NULL AUTO_INCREMENT,
  `certificate_id` bigint(20) NOT NULL,
  `child_position` tinyint(3) unsigned NOT NULL,
  `child_nom` varchar(255) NOT NULL,
  `child_prenom` varchar(255) NOT NULL,
  `child_naissance` varchar(10) NOT NULL,
  `child_lieu` varchar(255) NOT NULL,
  PRIMARY KEY (`child_id`),
  UNIQUE KEY `uq_certificate_child_position` (`certificate_id`,`child_position`),
  CONSTRAINT `certificate_children_ibfk_1` FOREIGN KEY (`certificate_id`) REFERENCES `certificates` (`certif_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE `documents` (
  `document_id` bigint(20) NOT NULL AUTO_INCREMENT,
  `certificate_id` bigint(20) NOT NULL,
  `version` int(11) NOT NULL CHECK (`version` > 0),
  `docx` varchar(500) NOT NULL,
  `pdf` varchar(500) DEFAULT NULL,
  `state` varchar(30) NOT NULL CHECK (`state` in ('pending','running','ready','partial','failed')),
  `error` text NOT NULL,
  `created` datetime NOT NULL DEFAULT current_timestamp(),
  `data` longtext NOT NULL,
  PRIMARY KEY (`document_id`),
  UNIQUE KEY `uq_document_version` (`certificate_id`,`version`),
  CONSTRAINT `documents_ibfk_1` FOREIGN KEY (`certificate_id`) REFERENCES `certificates` (`certif_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE `audit` (
  `audit_id` bigint(20) NOT NULL AUTO_INCREMENT,
  `at` datetime NOT NULL DEFAULT current_timestamp(),
  `actor` varchar(255) NOT NULL,
  `action` varchar(255) NOT NULL,
  `certificate_id` bigint(20) DEFAULT NULL,
  `details` longtext NOT NULL,
  PRIMARY KEY (`audit_id`),
  KEY `certificate_id` (`certificate_id`),
  CONSTRAINT `audit_ibfk_1` FOREIGN KEY (`certificate_id`) REFERENCES `certificates` (`certif_id`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE `drafts` (
  `user_id` bigint(20) NOT NULL,
  `draft_certif_kind` varchar(80) NOT NULL,
  `data_draft` longtext NOT NULL,
  PRIMARY KEY (`user_id`,`draft_certif_kind`),
  CONSTRAINT `drafts_ibfk_1` FOREIGN KEY (`user_id`) REFERENCES `users` (`id_user`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TRIGGER audit_no_update BEFORE UPDATE ON audit FOR EACH ROW SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Journal non modifiable';

CREATE TRIGGER audit_no_delete BEFORE DELETE ON audit FOR EACH ROW SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Journal non supprimable';
