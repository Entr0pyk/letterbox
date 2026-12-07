CREATE DATABASE IF NOT EXISTS userdata CHARACTER SET utf8mb4;
USE userdata;
CREATE TABLE IF NOT EXISTS `users` (
  `id` int NOT NULL AUTO_INCREMENT,
  `first_name` varchar(50) DEFAULT NULL,
  `last_name` varchar(50) DEFAULT NULL,
  `user_mail` varchar(255) DEFAULT NULL,
  `pswrd` varchar(255) DEFAULT NULL,
  `fav_genre` varchar(30) DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `user_mail` (`user_mail`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
CREATE TABLE IF NOT EXISTS films (
 id INT PRIMARY KEY, title VARCHAR(512) NOT NULL, release_year VARCHAR(4) NOT NULL,
 poster VARCHAR(255) NOT NULL, overview TEXT NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE IF NOT EXISTS user_films (
 user_id INT NOT NULL, film_id INT NOT NULL, rating TINYINT NULL, review TEXT NULL,
 favorite_slot TINYINT NULL, added_at TIMESTAMP(6) DEFAULT CURRENT_TIMESTAMP(6),
 PRIMARY KEY(user_id,film_id), UNIQUE(user_id,favorite_slot),
 FOREIGN KEY(user_id) REFERENCES users(id) ON DELETE CASCADE,
 FOREIGN KEY(film_id) REFERENCES films(id)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS film_lists (
 id INT AUTO_INCREMENT PRIMARY KEY, user_id INT NOT NULL, name VARCHAR(100) NOT NULL,
 UNIQUE(user_id,name), FOREIGN KEY(user_id) REFERENCES users(id) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE IF NOT EXISTS list_films (
 list_id INT NOT NULL, film_id INT NOT NULL, PRIMARY KEY(list_id,film_id),
 FOREIGN KEY(list_id) REFERENCES film_lists(id) ON DELETE CASCADE,
 FOREIGN KEY(film_id) REFERENCES films(id)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS film_activity (
 id BIGINT AUTO_INCREMENT PRIMARY KEY, user_id INT NOT NULL, description VARCHAR(800) NOT NULL,
 happened_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP, INDEX(user_id,id),
 FOREIGN KEY(user_id) REFERENCES users(id) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;


CREATE TABLE IF NOT EXISTS activity_reviews (
 activity_id BIGINT PRIMARY KEY, rating TINYINT NOT NULL, review TEXT NOT NULL,
 FOREIGN KEY(activity_id) REFERENCES film_activity(id) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS profile_photos (
 user_id INT PRIMARY KEY, photo BLOB NOT NULL,
 FOREIGN KEY(user_id) REFERENCES users(id) ON DELETE CASCADE
) ENGINE=InnoDB;
